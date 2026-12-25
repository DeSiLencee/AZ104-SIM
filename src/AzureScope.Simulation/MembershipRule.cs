using AzureScope.Core.Identity;
using System.Text.RegularExpressions;

namespace AzureScope.Simulation.Identity;

// Only the explicit predicates below can inspect a directory user.
public sealed class MembershipRule
{
    public static readonly string[] Properties = ["department","jobTitle","companyName","country","usageLocation",
        "accountEnabled","userType","displayName","userPrincipalName","city","state","employeeId","givenName","surname",
        "mail","mailNickname","postalCode"];
    public static readonly string[] Operators = ["-eq","-ne","-startsWith","-endsWith","-contains","-notContains","-in","-notIn"];
    readonly List<string> tokens = [];
    int pos;
    readonly Func<DirectoryUser,bool> predicate;
    public bool Matches(DirectoryUser user) => user.DeletedUtc == null && predicate(user);
    static DirectoryError Error(string reason) => new("Invalid membership rule. " + reason);
    public MembershipRule(string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > 3072)
            throw Error("Enter a rule of up to 3072 characters.");
        var lexer = new Regex("""\s+|[()\[\],]|"[^"\\\r\n]*"|-?[a-zA-Z.]+""", RegexOptions.NonBacktracking);
        int end = 0;
        foreach (Match m in lexer.Matches(text))
        {
            if (m.Index != end || (tokens.Count >= 256 && !char.IsWhiteSpace(m.Value[0]))) throw Error("Unsupported token or too many expressions.");
            if (!char.IsWhiteSpace(m.Value[0])) tokens.Add(m.Value);
            end += m.Length;
        }
        if (end != text.Length) throw Error("Check quotes and characters.");
        predicate = Or(0);
        if (pos != tokens.Count) throw Error("Unexpected token after expression.");
    }
    bool Take(string token)
    {
        if (pos >= tokens.Count || !string.Equals(tokens[pos],token,StringComparison.OrdinalIgnoreCase)) return false;
        pos++;
        return true;
    }
    string Next() => pos < tokens.Count ? tokens[pos++] : throw Error("Incomplete expression.");
    Func<DirectoryUser,bool> Or(int depth)
    {
        var result = And(depth);
        while (Take("-or"))
        {
            var left = result;
            var right = And(depth);
            result = u => left(u) || right(u);
        }
        return result;
    }
    Func<DirectoryUser,bool> And(int depth)
    {
        var result = Unary(depth);
        while (Take("-and"))
        {
            var left = result;
            var right = Unary(depth);
            result = u => left(u) && right(u);
        }
        return result;
    }
    Func<DirectoryUser,bool> Unary(int depth)
    {
        if (depth > 20) throw Error("Nesting exceeds 20 levels.");
        if (Take("-not"))
        {
            var inner = Unary(depth+1);
            return u => !inner(u);
        }
        if (Take("("))
        {
            var inner = Or(depth+1);
            if (!Take(")")) throw Error("Missing closing parenthesis.");
            return inner;
        }
        var field = Next();
        if (field=="user.mailNickName") field="user.mailNickname";
        var property = Properties.FirstOrDefault(p => field == "user." + p)
            ?? throw Error("Choose a supported user property with the displayed capitalization.");
        var op = Next().ToLowerInvariant();
        if (!Operators.Contains(op,StringComparer.OrdinalIgnoreCase)) throw Error("Unsupported operator.");
        var token = Next();
        bool equality = op is "-eq" or "-ne";
        if (property == "accountEnabled")
        {
            if (!equality || !bool.TryParse(token,out var flag)) throw Error("Use -eq or -ne with true or false.");
            return u => (u.Enabled == flag) == (op == "-eq");
        }
        string? value;
        HashSet<string>? choices=null;
        if (op is "-in" or "-notin")
        {
            if (token!="[") throw Error("Use a list of quoted strings inside brackets.");
            choices=new(StringComparer.OrdinalIgnoreCase);
            do
            {
                var item=Next();
                if (item[0]!='"') throw Error("List values must be double-quoted strings.");
                choices.Add(item[1..^1]);
            } while (Take(","));
            if (!Take("]")) throw Error("Expected comma or closing bracket.");
            value=null;
        }
        else if (token[0] == '"') value = token[1..^1];
        else if (token == "null" && equality && property is "department" or "companyName" or "country" or "jobTitle" or "userType" or "city" or "state" or "givenName" or "surname" or "mail" or "postalCode") value = null;
        else throw Error("Use double quotes for strings or a supported null comparison.");
        return u =>
        {
            string? actual = property switch
            {
                "city" => u.Profile.City, "state" => u.Profile.State, "employeeId" => u.Profile.EmployeeId,
                "givenName" => u.Profile.GivenName, "surname" => u.Profile.Surname, "mail" => u.Profile.Email,
                "mailNickname" => u.Nickname, "postalCode" => u.Profile.PostalCode,
                "department" => u.Profile.Department, "jobTitle" => u.Profile.JobTitle,
                "companyName" => u.Profile.CompanyName, "country" => u.Profile.Country,
                "usageLocation" => u.Profile.UsageLocation, "userType" => u.UserType,
                "displayName" => u.DisplayName, "userPrincipalName" => u.Upn,
                _ => throw Error("Unsupported property.")
            };
            const StringComparison mode = StringComparison.OrdinalIgnoreCase;
            return op switch
            {
                "-in" => choices!.Contains(actual!), "-notin" => !choices!.Contains(actual!),
                "-eq" => string.Equals(actual,value,mode), "-ne" => !string.Equals(actual,value,mode),
                "-startswith" => actual?.StartsWith(value!,mode) == true,
                "-endswith" => actual?.EndsWith(value!,mode) == true,
                "-contains" => actual?.Contains(value!,mode) == true,
                "-notcontains" => actual?.Contains(value!,mode) != true,
                _ => throw Error("Unsupported operator.")
            };
        };
    }
}
