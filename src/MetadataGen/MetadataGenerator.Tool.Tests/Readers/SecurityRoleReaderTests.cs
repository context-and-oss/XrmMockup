using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Xunit;
using XrmMockup.MetadataGenerator.Core.Readers;
using XrmMockup.MetadataGenerator.Tool.Context;
using XrmMockup.MetadataGenerator.Tool.Tests.Fixtures;

namespace XrmMockup.MetadataGenerator.Tool.Tests.Readers;

/// <summary>
/// Tests for SecurityRoleReader.
/// </summary>
public class SecurityRoleReaderTests : ReaderTestBase
{
    private readonly SecurityRoleReader _reader;

    private readonly Guid SystemAdministratorRoleId;
    private readonly Guid SystemCustomizerRoleId;
    private readonly Guid BasicUserRoleId;

    public SecurityRoleReaderTests()
    {
        // Role IDs are allocated per business unit, not copied from TypeDeclarations.
        var roles = Service.RetrieveMultiple(new QueryExpression("role")
        {
            ColumnSet = new ColumnSet("name"),
            Criteria = { Conditions = { new ConditionExpression("businessunitid", ConditionOperator.Equal, Crm.RootBusinessUnit.Id) } }
        }).Entities;
        Guid RoleId(string name) => roles.Single(r => r.GetAttributeValue<string>("name") == name).Id;
        SystemAdministratorRoleId = RoleId("System Administrator");
        SystemCustomizerRoleId = RoleId("System Customizer");
        BasicUserRoleId = RoleId("Basic User");

        // Seed the system tables consumed by the reader, not the joined result.
        var privilege = new Entity("privilege", Guid.NewGuid());
        privilege["privilegeid"] = privilege.Id;
        privilege["name"] = "prvReadAccount";
        privilege["accessright"] = (int)AccessRights.ReadAccess;
        privilege["canbeglobal"] = true;
        privilege["canbebasic"] = true;
        Crm.PopulateWith(privilege, new Entity("privilegeobjecttypecodes", Guid.NewGuid())
        {
            ["privilegeid"] = privilege.ToEntityReference(),
            ["objecttypecode"] = "account"
        });
        foreach (var roleId in new[] { SystemAdministratorRoleId, SystemCustomizerRoleId, BasicUserRoleId })
        {
            Crm.PopulateWith(new Entity("roleprivileges", Guid.NewGuid())
            {
                ["roleid"] = roleId,
                ["privilegeid"] = privilege.Id,
                ["privilegedepthmask"] = roleId == BasicUserRoleId ? 1 : 8
            });
        }

        var solution = new Solution(Guid.NewGuid()) { UniqueName = "TestSolution" };
        Crm.PopulateWith(solution, new SolutionComponent(Guid.NewGuid())
        {
            SolutionId = solution.ToEntityReference(),
            ComponentType = componenttype.Role,
            ObjectId = SystemCustomizerRoleId
        });

        _reader = new SecurityRoleReader(ServiceProvider, CreateLogger<SecurityRoleReader>());
    }

    #region Scenario Matrix Tests

    /// <summary>
    /// allSecurityRoles=true → all roles regardless of other settings.
    /// </summary>
    [Fact]
    public async Task GetSecurityRolesAsync_AllSecurityRolesTrue_ReturnsAllRoles()
    {
        var rootBusinessUnitId = Crm.RootBusinessUnit.Id;

        var result = await _reader.GetSecurityRolesAsync(
            rootBusinessUnitId,
            solutions: ["TestSolution"],
            securityRoles: ["System Administrator"],
            allSecurityRoles: true);

        Assert.Equal(3, result.Count);
    }

    /// <summary>
    /// No solutions, securityRoles=null (unset) → all roles (backward compat).
    /// </summary>
    [Fact]
    public async Task GetSecurityRolesAsync_NoSolutionsNullRoles_ReturnsAllRoles()
    {
        var rootBusinessUnitId = Crm.RootBusinessUnit.Id;

        var result = await _reader.GetSecurityRolesAsync(
            rootBusinessUnitId,
            solutions: [],
            securityRoles: null,
            allSecurityRoles: false);

        Assert.Equal(3, result.Count);
    }

    /// <summary>
    /// No solutions, securityRoles=[] (explicit empty) → no roles.
    /// </summary>
    [Fact]
    public async Task GetSecurityRolesAsync_NoSolutionsExplicitEmptyRoles_ReturnsEmpty()
    {
        var rootBusinessUnitId = Crm.RootBusinessUnit.Id;

        var result = await _reader.GetSecurityRolesAsync(
            rootBusinessUnitId,
            solutions: [],
            securityRoles: [],
            allSecurityRoles: false);

        Assert.NotNull(result);
        Assert.Empty(result);
    }

    /// <summary>
    /// No solutions, securityRoles=["X"] → only named roles (not all roles).
    /// </summary>
    [Fact]
    public async Task GetSecurityRolesAsync_NoSolutionsNamedRoles_ReturnsOnlyNamedRoles()
    {
        var rootBusinessUnitId = Crm.RootBusinessUnit.Id;

        var result = await _reader.GetSecurityRolesAsync(
            rootBusinessUnitId,
            solutions: [],
            securityRoles: ["System Administrator"],
            allSecurityRoles: false);

        Assert.Equal(SystemAdministratorRoleId, Assert.Single(result).Key);
    }

    /// <summary>
    /// Solutions specified, no named roles → solution roles only.
    /// </summary>
    [Fact]
    public async Task GetSecurityRolesAsync_WithSolutionsNoNamedRoles_ReturnsSolutionRolesOnly()
    {
        var rootBusinessUnitId = Crm.RootBusinessUnit.Id;

        var result = await _reader.GetSecurityRolesAsync(
            rootBusinessUnitId,
            solutions: ["TestSolution"],
            securityRoles: null,
            allSecurityRoles: false);

        Assert.Equal(SystemCustomizerRoleId, Assert.Single(result).Key);
    }

    /// <summary>
    /// Solutions specified + named roles → union of both.
    /// </summary>
    [Fact]
    public async Task GetSecurityRolesAsync_WithSolutionsAndNamedRoles_ReturnsBoth()
    {
        var rootBusinessUnitId = Crm.RootBusinessUnit.Id;

        var result = await _reader.GetSecurityRolesAsync(
            rootBusinessUnitId,
            solutions: ["TestSolution"],
            securityRoles: ["System Administrator"],
            allSecurityRoles: false);

        Assert.Equal(2, result.Count);
        Assert.Contains(SystemAdministratorRoleId, result.Keys);
        Assert.Contains(SystemCustomizerRoleId, result.Keys);
    }

    /// <summary>
    /// Non-existent solution → empty result (no roles in that solution).
    /// </summary>
    [Fact]
    public async Task GetSecurityRolesAsync_NonExistentSolution_ReturnsEmptyOrFiltered()
    {
        var rootBusinessUnitId = Crm.RootBusinessUnit.Id;

        var result = await _reader.GetSecurityRolesAsync(
            rootBusinessUnitId,
            solutions: ["NonExistentSolution123"],
            securityRoles: null,
            allSecurityRoles: false);

        Assert.Empty(result);
    }

    #endregion

    #region Edge Cases

    /// <summary>
    /// Tests that when additional role names don't exist,
    /// the reader does not throw an exception and returns gracefully.
    /// </summary>
    [Fact]
    public async Task GetSecurityRolesAsync_AdditionalRolesNotFound_DoesNotFail()
    {
        var rootBusinessUnitId = Crm.RootBusinessUnit.Id;

        var result = await _reader.GetSecurityRolesAsync(
            rootBusinessUnitId,
            solutions: ["TestSolution"],
            securityRoles: ["NonExistentRole1", "NonExistentRole2"],
            allSecurityRoles: false);

        Assert.Equal(SystemCustomizerRoleId, Assert.Single(result).Key);
    }

    /// <summary>
    /// Tests that the method handles empty arrays gracefully.
    /// </summary>
    [Fact]
    public async Task GetSecurityRolesAsync_EmptyArrays_ReturnsEmpty()
    {
        var rootBusinessUnitId = Crm.RootBusinessUnit.Id;

        var result = await _reader.GetSecurityRolesAsync(
            rootBusinessUnitId,
            solutions: [],
            securityRoles: [],
            allSecurityRoles: false);

        Assert.NotNull(result);
        Assert.Empty(result);
    }

    /// <summary>
    /// Tests that multiple solutions are handled correctly.
    /// </summary>
    [Fact]
    public async Task GetSecurityRolesAsync_MultipleSolutions_HandlesCorrectly()
    {
        var rootBusinessUnitId = Crm.RootBusinessUnit.Id;

        var result = await _reader.GetSecurityRolesAsync(
            rootBusinessUnitId,
            solutions: ["Solution1", "Solution2", "Solution3"],
            securityRoles: null,
            allSecurityRoles: false);

        Assert.Empty(result);
    }

    /// <summary>
    /// Tests cancellation token support.
    /// </summary>
    [Fact]
    public async Task GetSecurityRolesAsync_WithCancellationToken_AcceptsToken()
    {
        var rootBusinessUnitId = Crm.RootBusinessUnit.Id;
        using var cts = new CancellationTokenSource();

        var result = await _reader.GetSecurityRolesAsync(
            rootBusinessUnitId,
            solutions: [],
            securityRoles: null,
            allSecurityRoles: false,
            ct: cts.Token);

        Assert.NotNull(result);
    }

    #endregion

    [Fact]
    public async Task GetSecurityRolesAsync_ReturnsSecurityRoles()
    {
        var rootBusinessUnitId = Crm.RootBusinessUnit.Id;

        var result = await _reader.GetSecurityRolesAsync(rootBusinessUnitId, [], null, false);

        Assert.NotNull(result);
        Assert.NotEmpty(result);
    }

    [Fact]
    public async Task GetSecurityRolesAsync_ReturnsDictionaryOfGuidToSecurityRole()
    {
        var rootBusinessUnitId = Crm.RootBusinessUnit.Id;

        var result = await _reader.GetSecurityRolesAsync(rootBusinessUnitId, [], null, false);

        var resultType = result.GetType();
        Assert.True(resultType.IsGenericType);
        Assert.Equal("Dictionary`2", resultType.Name);
        var typeArgs = resultType.GetGenericArguments();
        Assert.Equal(typeof(Guid), typeArgs[0]);
        Assert.Contains("SecurityRole", typeArgs[1].Name);
    }

    [Fact]
    public async Task GetSecurityRolesAsync_ContainsSystemAdministratorRole()
    {
        var rootBusinessUnitId = Crm.RootBusinessUnit.Id;

        var result = await _reader.GetSecurityRolesAsync(rootBusinessUnitId, [], null, false);

        Assert.True(result.ContainsKey(SystemAdministratorRoleId));
        Assert.Equal("System Administrator", result[SystemAdministratorRoleId].Name);
    }

    [Fact]
    public async Task GetSecurityRolesAsync_ContainsSystemCustomizerRole()
    {
        var rootBusinessUnitId = Crm.RootBusinessUnit.Id;

        var result = await _reader.GetSecurityRolesAsync(rootBusinessUnitId, [], null, false);

        Assert.True(result.ContainsKey(SystemCustomizerRoleId));
        Assert.Equal("System Customizer", result[SystemCustomizerRoleId].Name);
    }

    [Fact]
    public async Task GetSecurityRolesAsync_ContainsBasicUserRole()
    {
        var rootBusinessUnitId = Crm.RootBusinessUnit.Id;

        var result = await _reader.GetSecurityRolesAsync(rootBusinessUnitId, [], null, false);

        Assert.True(result.ContainsKey(BasicUserRoleId));
        Assert.Equal("Basic User", result[BasicUserRoleId].Name);
    }

    [Fact]
    public async Task GetSecurityRolesAsync_SystemAdministratorHasPrivileges()
    {
        var rootBusinessUnitId = Crm.RootBusinessUnit.Id;

        var result = await _reader.GetSecurityRolesAsync(rootBusinessUnitId, [], null, false);

        var sysAdmin = result[SystemAdministratorRoleId];
        var read = sysAdmin.Privileges["account"][AccessRights.ReadAccess];
        Assert.Equal(PrivilegeDepth.Global, read.PrivilegeDepth);
        Assert.True(read.CanBeGlobal);
        Assert.Equal(PrivilegeDepth.Basic, result[BasicUserRoleId].Privileges["account"][AccessRights.ReadAccess].PrivilegeDepth);
    }

    [Fact]
    public async Task GetSecurityRolesAsync_AllRolesHaveNames()
    {
        var rootBusinessUnitId = Crm.RootBusinessUnit.Id;

        var result = await _reader.GetSecurityRolesAsync(rootBusinessUnitId, [], null, false);

        Assert.NotEmpty(result);
        foreach (var role in result.Values)
        {
            Assert.False(string.IsNullOrEmpty(role.Name), $"Role {role.RoleId} is missing a name");
        }
    }

    [Fact]
    public async Task GetSecurityRolesAsync_DictionaryKeyMatchesRoleId()
    {
        var rootBusinessUnitId = Crm.RootBusinessUnit.Id;

        var result = await _reader.GetSecurityRolesAsync(rootBusinessUnitId, [], null, false);

        Assert.NotEmpty(result);
        foreach (var kvp in result)
        {
            Assert.Equal(kvp.Key, kvp.Value.RoleId);
            Assert.NotEqual(Guid.Empty, kvp.Value.RoleId);
        }
    }

    [Fact]
    public async Task GetSecurityRolesAsync_RolesWithPrivilegesHaveValidDepth()
    {
        var rootBusinessUnitId = Crm.RootBusinessUnit.Id;

        var result = await _reader.GetSecurityRolesAsync(rootBusinessUnitId, [], null, false);

        var rolesWithPrivileges = result.Values.Where(r => r.Privileges.Count > 0).ToList();
        Assert.NotEmpty(rolesWithPrivileges);

        foreach (var role in rolesWithPrivileges)
        {
            foreach (var entityPrivileges in role.Privileges)
            {
                foreach (var privilege in entityPrivileges.Value)
                {
                    Assert.True(
                        privilege.Value.PrivilegeDepth == PrivilegeDepth.Basic ||
                        privilege.Value.PrivilegeDepth == PrivilegeDepth.Local ||
                        privilege.Value.PrivilegeDepth == PrivilegeDepth.Deep ||
                        privilege.Value.PrivilegeDepth == PrivilegeDepth.Global ||
                        privilege.Value.PrivilegeDepth == PrivilegeDepth.RecordFilter,
                        $"Role '{role.Name}' has invalid privilege depth: {privilege.Value.PrivilegeDepth}");
                }
            }
        }
    }

    [Fact]
    public async Task GetSecurityRolesAsync_PrivilegesHaveValidAccessRights()
    {
        var rootBusinessUnitId = Crm.RootBusinessUnit.Id;

        var result = await _reader.GetSecurityRolesAsync(rootBusinessUnitId, [], null, false);

        var roleWithPrivileges = result.Values.First(r => r.Privileges.Count > 0);
        foreach (var entityPrivileges in roleWithPrivileges.Privileges)
        {
            foreach (var privilege in entityPrivileges.Value)
            {
                Assert.Equal(privilege.Key, privilege.Value.AccessRight);
                Assert.NotEqual(AccessRights.None, privilege.Value.AccessRight);
            }
        }
    }

    [Fact]
    public async Task GetSecurityRolesAsync_ConsistentResultsOnMultipleCalls()
    {
        var rootBusinessUnitId = Crm.RootBusinessUnit.Id;

        var result1 = await _reader.GetSecurityRolesAsync(rootBusinessUnitId, [], null, false);
        var result2 = await _reader.GetSecurityRolesAsync(rootBusinessUnitId, [], null, false);

        Assert.Equal(result1.Count, result2.Count);
        Assert.Equal(result1[SystemAdministratorRoleId].Name, result2[SystemAdministratorRoleId].Name);
    }
}
