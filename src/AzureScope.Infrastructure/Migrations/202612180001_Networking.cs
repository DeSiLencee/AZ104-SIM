using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AzureScope.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612180001_Networking")]
public sealed class Networking:Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)=>migrationBuilder.Sql("""
        CREATE TABLE Networks (
            Id TEXT PRIMARY KEY NOT NULL, GroupId TEXT NOT NULL REFERENCES ResourceGroups(Id) ON DELETE RESTRICT,
            IsVnet INTEGER NOT NULL, Name TEXT NOT NULL COLLATE NOCASE, Location TEXT NOT NULL, Tags TEXT NOT NULL,
            CreatedUtc TEXT NOT NULL, UpdatedUtc TEXT NOT NULL, ViewedUtc TEXT, Version TEXT NOT NULL,
            UNIQUE(GroupId, IsVnet, Name));
        CREATE TABLE NetworkSpaces (
            Id TEXT PRIMARY KEY NOT NULL, ParentId TEXT NOT NULL REFERENCES Networks(Id) ON DELETE CASCADE,
            Prefix TEXT NOT NULL, UNIQUE(ParentId, Prefix));
        CREATE TABLE Subnets (
            Id TEXT PRIMARY KEY NOT NULL, ParentId TEXT NOT NULL REFERENCES Networks(Id) ON DELETE CASCADE,
            Name TEXT NOT NULL COLLATE NOCASE, CreatedUtc TEXT NOT NULL, UpdatedUtc TEXT NOT NULL,
            Prefix TEXT NOT NULL, NsgId TEXT REFERENCES Networks(Id) ON DELETE RESTRICT, UNIQUE(ParentId,Name));
        CREATE TABLE Peerings (
            Id TEXT PRIMARY KEY NOT NULL, ParentId TEXT NOT NULL REFERENCES Networks(Id) ON DELETE CASCADE,
            Name TEXT NOT NULL COLLATE NOCASE, CreatedUtc TEXT NOT NULL, UpdatedUtc TEXT NOT NULL,
            RemoteId TEXT NOT NULL REFERENCES Networks(Id) ON DELETE RESTRICT, State TEXT NOT NULL,
            Access INTEGER NOT NULL, Forward INTEGER NOT NULL, UNIQUE(ParentId,Name), UNIQUE(ParentId,RemoteId));
        CREATE TABLE SecurityRules (
            Id TEXT PRIMARY KEY NOT NULL, ParentId TEXT NOT NULL REFERENCES Networks(Id) ON DELETE CASCADE,
            Name TEXT NOT NULL COLLATE NOCASE, CreatedUtc TEXT NOT NULL, UpdatedUtc TEXT NOT NULL,
            "Default" INTEGER NOT NULL, Direction TEXT NOT NULL, Priority INTEGER NOT NULL,
            Source TEXT NOT NULL, Destination TEXT NOT NULL, SourcePorts TEXT NOT NULL, DestinationPorts TEXT NOT NULL,
            Protocol TEXT NOT NULL, Action TEXT NOT NULL, Description TEXT,
            UNIQUE(ParentId,Name), UNIQUE(ParentId,Direction,Priority));
        CREATE INDEX IX_Subnets_Nsg ON Subnets(NsgId);
        CREATE INDEX IX_Peerings_Remote ON Peerings(RemoteId);
        """);
    protected override void Down(MigrationBuilder migrationBuilder)=>throw new NotSupportedException("Networking data must be preserved.");
}
