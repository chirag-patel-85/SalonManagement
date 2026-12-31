using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using SalonManagement.Infrastructure;
using Xunit;

namespace SalonManagement.Api.Tests;

public sealed class PackageTests : IAsyncLifetime
{
    private readonly SalonFactory factory = new(); private HttpClient client = null!;
    private const string Root = "/api/operations/packages";
    private Guid serviceId;
    public async Task InitializeAsync()
    {
        client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await Login("owner@salon.local"); await Select(DevelopmentSeed.CentralId);
        serviceId = (await Get("/api/operations/services")).GetProperty("items")[0].GetProperty("id").GetGuid();
    }
    public Task DisposeAsync() { client.Dispose(); factory.Dispose(); return Task.CompletedTask; }
    private async Task<JsonElement> Get(string path) => await client.GetFromJsonAsync<JsonElement>(path);
    private async Task<HttpResponseMessage> Send(string path, object body, HttpMethod? method = null)
    {
        var csrf = await Get("/api/auth/csrf"); using var request = new HttpRequestMessage(method ?? HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", csrf.GetProperty("token").GetString()); return await client.SendAsync(request);
    }
    private static async Task<JsonElement> Body(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync(); Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {text}"); return JsonDocument.Parse(text).RootElement.Clone();
    }
    private async Task Login(string email) => await Body(await Send("/api/auth/login", new { email, password = "LocalDemo!2026" }));
    private async Task Select(Guid id) => await Body(await Send("/api/session/branch", new { branchId = id }));
    private object Input(string name = "Three visits", decimal price = 200, Guid? version = null, int quantity = 3, decimal unitPrice = 100, Guid? service = null, int days = 60, string until = "2035-12-31") => new { name, price, durationDays = days, validUntil = until, version, items = new[] { new { serviceId = service ?? serviceId, quantity, unitPrice } } };

    [Fact]
    public async Task Creates_calculates_details_and_replaces_items_when_editing()
    {
        var other = (await Get("/api/operations/services")).GetProperty("items").EnumerateArray().Select(x => x.GetProperty("id").GetGuid()).First(x => x != serviceId);
        var created = await Body(await Send(Root, new { name = "Three visits", durationDays = 60, validUntil = "2035-12-31", price = 200, items = new[] { new { serviceId, quantity = 3, unitPrice = 100m }, new { serviceId = other, quantity = 2, unitPrice = 50m } } })); var id = created.GetProperty("id").GetGuid();
        Assert.Equal(400, created.GetProperty("worth").GetDecimal()); Assert.Equal(200, created.GetProperty("savings").GetDecimal()); Assert.Equal(50m, created.GetProperty("savingsPercent").GetDecimal()); Assert.Equal(2, created.GetProperty("items").GetArrayLength());
        var updated = await Body(await Send(Root + $"/{id}", Input("Edited", 50, created.GetProperty("version").GetGuid(), 2, 40.125m), HttpMethod.Put));
        Assert.Equal(80.25m, updated.GetProperty("worth").GetDecimal()); Assert.Equal(1, updated.GetProperty("items").GetArrayLength());
        Assert.Equal("Edited", (await Get(Root + $"/{id}")).GetProperty("name").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + $"/{id}", Input(version: created.GetProperty("version").GetGuid()), HttpMethod.Put)).StatusCode);
        Assert.Equal(80.25m, (await Get(Root + $"/{id}")).GetProperty("worth").GetDecimal());
    }

    [Fact]
    public async Task Deletion_is_recoverable_and_retains_service_snapshots()
    {
        var package = await Body(await Send(Root, Input())); var id = package.GetProperty("id").GetGuid();
        var deleted = await Body(await Send(Root + $"/{id}/delete", new { version = package.GetProperty("version").GetGuid() }));
        Assert.False(deleted.GetProperty("isActive").GetBoolean()); Assert.Equal(1, (await Get(Root + "?active=false")).GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + $"/{id}/restore", new { version = package.GetProperty("version").GetGuid() })).StatusCode);
        var restored = await Body(await Send(Root + $"/{id}/restore", new { version = deleted.GetProperty("version").GetGuid() })); Assert.True(restored.GetProperty("isActive").GetBoolean());
        var service = await Get($"/api/operations/services/{serviceId}"); await Body(await Send($"/api/operations/services/{serviceId}/delete", new { version = service.GetProperty("version").GetGuid() }));
        Assert.Equal(package.GetProperty("items")[0].GetProperty("serviceName").GetString(), (await Get(Root + $"/{id}")).GetProperty("items")[0].GetProperty("serviceName").GetString());
        deleted = await Body(await Send(Root + $"/{id}/delete", new { version = restored.GetProperty("version").GetGuid() }));
        Assert.Equal(HttpStatusCode.Conflict, (await Send(Root + $"/{id}/restore", new { version = deleted.GetProperty("version").GetGuid() })).StatusCode);
    }

    [Fact]
    public async Task Filters_sorting_and_expiry_are_server_calculated()
    {
        await Body(await Send(Root, Input("Sort low", 2, until: "2000-01-01"))); await Body(await Send(Root, Input("Sort high", 1000)));
        var result = await Get(Root + "?q=Sort&sort=price&descending=true&pageSize=1"); Assert.Equal(2, result.GetProperty("total").GetInt32()); Assert.Equal("Sort high", result.GetProperty("items")[0].GetProperty("name").GetString());
        Assert.Equal("Sort low", (await Get(Root + "?q=Sort&sort=price&descending=true&pageSize=1&page=2")).GetProperty("items")[0].GetProperty("name").GetString());
        Assert.True((await Get(Root + "?validity=expired")).GetProperty("items")[0].GetProperty("isExpired").GetBoolean());
        Assert.Equal(1, (await Get(Root + "?validity=current")).GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(Root + "?sort=bad")).StatusCode);
    }

    [Fact]
    public async Task Invalid_lines_prices_dates_and_duplicate_names_are_rejected_atomically()
    {
        foreach (var input in new[] { Input(name: "  "), Input(quantity: 0), Input(days: 0), Input(unitPrice: -1), Input(price: 1.00001m), Input(until: "0001-01-01"), Input(service: Guid.NewGuid()) })
            Assert.Equal(HttpStatusCode.BadRequest, (await Send(Root, input)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(Root, new { name = "Empty", price = 0, durationDays = 1, validUntil = "2035-01-01", items = Array.Empty<object>() })).StatusCode);
        var line = new { serviceId, quantity = 1, unitPrice = 10 };
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(Root, new { name = "Repeated", price = 0, durationDays = 1, validUntil = "2035-01-01", items = new[] { line, line } })).StatusCode);
        Assert.Equal(0, (await Get(Root)).GetProperty("total").GetInt32());
        await Body(await Send(Root, Input())); Assert.Equal(HttpStatusCode.Conflict, (await Send(Root, Input(" three visits "))).StatusCode);
        Assert.Equal(1, (await Get(Root)).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Permissions_branch_isolation_and_csrf_are_enforced()
    {
        var package = await Body(await Send(Root, Input())); var id = package.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Root, Input("Missing csrf"))).StatusCode);
        await Select(DevelopmentSeed.RiversideId); Assert.Equal(0, (await Get(Root)).GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(Root + $"/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(Root, Input())).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Send("/api/auth/logout", new { })).StatusCode); await Login("reception@salon.local"); await Select(DevelopmentSeed.CentralId);
        Assert.Equal(1, (await Get(Root)).GetProperty("total").GetInt32()); Assert.Equal(HttpStatusCode.Forbidden, (await Send(Root, Input())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(Root + $"/{id}/delete", new { version = package.GetProperty("version").GetGuid() })).StatusCode);
    }

    [Fact]
    public async Task Zero_worth_and_premium_packages_have_defined_savings()
    {
        var zero = await Body(await Send(Root, Input("Free", 0, unitPrice: 0))); Assert.Equal(0, zero.GetProperty("savingsPercent").GetDecimal());
        var premium = await Body(await Send(Root, Input("Premium", 400))); Assert.Equal(-100, premium.GetProperty("savings").GetDecimal()); Assert.Equal(-33.33m, premium.GetProperty("savingsPercent").GetDecimal());
    }
}
