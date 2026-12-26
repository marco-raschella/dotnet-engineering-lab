using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EngineeringLab.IntegrationTests;

public class BookingApiTests
{
    [Fact]
    public async Task Concurrent_posts_with_the_same_tag_cannot_both_reserve()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();
        using var before = await client.GetAsync("/bookings/matinee");
        string tag = before.Headers.ETag!.ToString();

        Task<HttpResponseMessage> first = PostAsync(client, "matinee", 1, tag);
        Task<HttpResponseMessage> second = PostAsync(client, "matinee", 1, tag);
        using var firstResponse = await first;
        using var secondResponse = await second;

        Assert.Contains(HttpStatusCode.OK, new[] { firstResponse.StatusCode, secondResponse.StatusCode });
        Assert.Contains(HttpStatusCode.PreconditionFailed, new[] { firstResponse.StatusCode, secondResponse.StatusCode });
        using var after = await client.GetAsync("/bookings/matinee");
        Assert.NotEqual(tag, after.Headers.ETag!.ToString());
        Assert.Equal(new BookingBody(2, 1), await after.Content.ReadFromJsonAsync<BookingBody>());
    }

    [Fact]
    public async Task Wildcard_checks_existence_and_capacity_still_applies()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();
        using var accepted = await PostAsync(client, "matinee", 2, "*");
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        using var full = await PostAsync(client, "matinee", 1, "*");
        Assert.Equal(HttpStatusCode.Conflict, full.StatusCode);
        Assert.Equal("application/problem+json", full.Content.Headers.ContentType?.MediaType);
        using var missing = await PostAsync(client, "missing", 1, "*");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Theory]
    [InlineData(null, 1, 428)]
    [InlineData("invalid", 1, 400)]
    [InlineData("*, \"other\"", 1, 400)]
    [InlineData("*, invalid", 1, 400)]
    [InlineData("*", 0, 400)]
    public async Task Invalid_or_missing_preconditions_do_not_change_booking(string? tag, int seats, int status)
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();
        using var response = await PostAsync(client, "matinee", seats, tag);
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(new BookingBody(2, 0), await client.GetFromJsonAsync<BookingBody>("/bookings/matinee"));
    }

    [Fact]
    public async Task Weak_tags_do_not_match_but_a_matching_strong_tag_in_a_list_does()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();
        using var initial = await client.GetAsync("/bookings/matinee");
        string tag = initial.Headers.ETag!.ToString();
        using var weak = await PostAsync(client, "matinee", 1, $"W/{tag}");
        Assert.Equal(HttpStatusCode.PreconditionFailed, weak.StatusCode);
        using var strong = await PostAsync(client, "matinee", 1, $"\"different\", {tag}");
        Assert.Equal(HttpStatusCode.OK, strong.StatusCode);
    }

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string id, int seats, string? tag)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/bookings/{id}")
        {
            Content = JsonContent.Create(new { seats })
        };
        if (tag is not null)
        {
            request.Headers.TryAddWithoutValidation("If-Match", tag);
        }

        return await client.SendAsync(request);
    }

    public sealed record BookingBody(int Capacity, int Reserved);
}
