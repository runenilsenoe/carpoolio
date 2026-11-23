using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Carpoolio.Api.Contracts;
using Carpoolio.Api.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Carpoolio.Api.Tests;

[Collection("api")]
public class AdminTests(ApiFixture fixture)
{
    [Fact]
    public void Access_is_disabled_by_default_and_ignores_invalid_ids()
    {
        var user = new UserDto(Guid.NewGuid(), "Operator");
        Assert.False(new AdminAccess(new ConfigurationBuilder().Build()).Allows(user));
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ADMIN_USER_IDS"] = $"invalid, ,{Guid.Empty}, {user.Id}",
        }).Build();
        var access = new AdminAccess(configuration);
        Assert.True(access.Allows(user));
        Assert.False(access.Allows(null));
        Assert.False(access.Allows(new UserDto(Guid.NewGuid(), user.Username)));
        Assert.False(access.Allows(new UserDto(Guid.Empty, "Empty")));
    }

    [Fact]
    public async Task Only_selected_session_can_read_overview_even_with_matching_phone()
    {
        var client = fixture.Factory.CreateClient();
        var identity = await client.PostAsJsonAsync("/api/identity", new IdentityInput("Admin test", "91234567"));
        identity.EnsureSuccessStatusCode();
        var user = (await identity.Content.ReadFromJsonAsync<UserDto>())!;
        var session = identity.Headers.GetValues("Set-Cookie");
        var cookie = System.Linq.Enumerable.First(session).Split(';')[0];
        using var factory = fixture.Factory.WithWebHostBuilder(builder => builder.UseSetting("ADMIN_USER_IDS", user.Id.ToString()));
        var admin = factory.CreateClient();
        admin.DefaultRequestHeaders.Add("Cookie", cookie);
        var access = await admin.GetFromJsonAsync<AccessResponse>("/api/admin/access");
        Assert.True(access!.IsAdmin);
        var created = await admin.PostAsJsonAsync("/api/events", new EventInput("Admin overview test", "2027-05-12", null, "Mountains"));
        created.EnsureSuccessStatusCode();
        var response = await admin.GetAsync("/api/admin/overview");
        response.EnsureSuccessStatusCode();
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains("Admin overview test", json);
        Assert.Contains("Admin test", json);
        Assert.DoesNotContain("91234567", json);
        Assert.DoesNotContain("phone", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("token", json, StringComparison.OrdinalIgnoreCase);

        var stranger = factory.CreateClient();
        Assert.False((await stranger.GetFromJsonAsync<AccessResponse>("/api/admin/access"))!.IsAdmin);
        Assert.Equal(HttpStatusCode.Unauthorized, (await stranger.GetAsync("/api/admin/overview")).StatusCode);
        var duplicate = await stranger.PostAsJsonAsync("/api/identity", new IdentityInput("Admin test", "91234567"));
        duplicate.EnsureSuccessStatusCode();
        Assert.False((await stranger.GetFromJsonAsync<AccessResponse>("/api/admin/access"))!.IsAdmin);
        Assert.Equal(HttpStatusCode.Forbidden, (await stranger.GetAsync("/api/admin/overview")).StatusCode);
        // A revoked grant is checked on each request, not just when the session is issued.
        client.DefaultRequestHeaders.Add("Cookie", cookie);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/admin/overview")).StatusCode);
    }

    private sealed record AccessResponse(bool IsAdmin);
}
