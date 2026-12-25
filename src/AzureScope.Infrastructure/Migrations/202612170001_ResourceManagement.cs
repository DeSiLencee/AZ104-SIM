using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AzureScope.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612170001_ResourceManagement")]
public sealed class ResourceManagement : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        CREATE TABLE Tenants (Id TEXT NOT NULL PRIMARY KEY, Name TEXT NOT NULL);
        CREATE UNIQUE INDEX IX_Tenants_Name ON Tenants(Name);
        CREATE TABLE Subscriptions (
            Id TEXT NOT NULL PRIMARY KEY, TenantId TEXT NOT NULL REFERENCES Tenants(Id) ON DELETE RESTRICT,
            Name TEXT NOT NULL, TrainingKey TEXT NOT NULL, State INTEGER NOT NULL, CreatedUtc TEXT NOT NULL);
        CREATE INDEX IX_Subscriptions_TenantId ON Subscriptions(TenantId);
        CREATE UNIQUE INDEX IX_Subscriptions_TrainingKey ON Subscriptions(TrainingKey);
        CREATE TABLE ResourceGroups (
            Id TEXT NOT NULL PRIMARY KEY, SubscriptionId TEXT NOT NULL REFERENCES Subscriptions(Id) ON DELETE RESTRICT,
            Name TEXT NOT NULL, NameKey TEXT NOT NULL, Location TEXT NOT NULL, ProvisioningState TEXT NOT NULL,
            CreatedUtc TEXT NOT NULL, UpdatedUtc TEXT NOT NULL, Version TEXT NOT NULL);
        CREATE UNIQUE INDEX IX_ResourceGroups_SubscriptionId_NameKey ON ResourceGroups(SubscriptionId, NameKey);
        CREATE TABLE GroupTags (
            GroupId TEXT NOT NULL REFERENCES ResourceGroups(Id) ON DELETE CASCADE,
            NameKey TEXT NOT NULL, Name TEXT NOT NULL, Value TEXT NOT NULL, PRIMARY KEY(GroupId, NameKey));
        CREATE TABLE ManagementEvents (
            Id TEXT NOT NULL PRIMARY KEY, CorrelationId TEXT NOT NULL, TimestampUtc TEXT NOT NULL,
            SubscriptionId TEXT NOT NULL, GroupName TEXT NOT NULL, ResourceId TEXT NOT NULL,
            Operation TEXT NOT NULL, Status TEXT NOT NULL, Detail TEXT NOT NULL, Caller TEXT NOT NULL, Category TEXT NOT NULL);
        CREATE INDEX IX_ManagementEvents_SubscriptionId_GroupName_TimestampUtc ON ManagementEvents(SubscriptionId, GroupName, TimestampUtc);
        CREATE INDEX IX_ManagementEvents_TimestampUtc ON ManagementEvents(TimestampUtc);
        CREATE TABLE RecentGroups (
            GroupId TEXT NOT NULL PRIMARY KEY REFERENCES ResourceGroups(Id) ON DELETE CASCADE, ViewedUtc TEXT NOT NULL);
        CREATE TABLE GroupDependencies (
            GroupId TEXT NOT NULL REFERENCES ResourceGroups(Id) ON DELETE RESTRICT, ResourceId TEXT NOT NULL,
            PRIMARY KEY(GroupId, ResourceId));
        CREATE TABLE Deployments (
            Id TEXT NOT NULL PRIMARY KEY, Name TEXT NOT NULL, ScopeId TEXT NOT NULL,
            ProvisioningState TEXT NOT NULL, TimestampUtc TEXT NOT NULL, CorrelationId TEXT NOT NULL, Error TEXT);
        CREATE INDEX IX_Deployments_ScopeId ON Deployments(ScopeId);
        CREATE TABLE DeploymentOperations (
            Id TEXT NOT NULL PRIMARY KEY, DeploymentId TEXT NOT NULL REFERENCES Deployments(Id) ON DELETE CASCADE,
            TargetId TEXT NOT NULL, Error TEXT);
        CREATE INDEX IX_DeploymentOperations_DeploymentId ON DeploymentOperations(DeploymentId);
        """);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        throw new NotSupportedException("Downgrading would delete learner data. Restore a backup instead.");
}
