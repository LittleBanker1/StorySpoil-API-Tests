
using NUnit.Framework;
using RestSharp;
using RestSharp.Authenticators;
using System.Net;
using System.Text.Json;
using StorySpoil.Tests.DTOs;

namespace StorySpoil.Tests;

[TestFixture]
public class StoryTests
{
    private RestClient client = null!;
    private const string BaseUrl = "http://144.91.123.158:100/api";
    private static string storyId = null!;

    [OneTimeSetUp]
    public async Task Setup()
    {
        using var authClient = new RestClient(BaseUrl);

        var request = new RestRequest("User/Authentication", Method.Post);

        request.AddJsonBody(new
        {
            userName = Environment.GetEnvironmentVariable("STORY_USERNAME"),
            password = Environment.GetEnvironmentVariable("STORY_PASSWORD")
        });

        var response = await authClient.ExecuteAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        using var json = JsonDocument.Parse(response.Content!);

        string token = json.RootElement
            .GetProperty("accessToken").GetString()!;

        Assert.That(token, Is.Not.Null.And.Not.Empty);

        client = new RestClient(new RestClientOptions(BaseUrl)
        {
            Authenticator = new JwtAuthenticator(token)
        });
    }

    [Test, Order(1)]
    public async Task CreateStoryWithRequiredFields()
    {
        var request = new RestRequest("Story/Create", Method.Post);

        var story = new StoryDTO
        {
            Title = $"Test Story {Guid.NewGuid()}",
            Description = "This is an automated test story.",
            Url = ""
        };

        request.AddJsonBody(story);

        var response = await client.ExecuteAsync<ApiResponseDTO>(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(response.Data, Is.Not.Null);
        Assert.That(response.Data!.StoryId, Is.Not.Null.And.Not.Empty);
        Assert.That(response.Data.Msg, Is.EqualTo("Successfully created!"));

        storyId = response.Data.StoryId!;
    }

    [Test, Order(2)]
    public async Task EditCreatedStory()
    {
        var request = new RestRequest("Story/Edit/{storyId}", Method.Put);
        request.AddUrlSegment("storyId", storyId);

        var story = new StoryDTO
        {
            Title = $"Edited Story {Guid.NewGuid()}",
            Description = "This story has been successfully edited.",
            Url = ""
        };

        request.AddJsonBody(story);

        var response = await client.ExecuteAsync<ApiResponseDTO>(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Data, Is.Not.Null);
        Assert.That(response.Data!.Msg, Is.EqualTo("Successfully edited"));
    }

    [Test, Order(3)]
    public async Task GetAllStories()
    {
        var request = new RestRequest("Story/All", Method.Get);

        var response = await client.ExecuteAsync<List<StoryDTO>>(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Data, Is.Not.Null);
        Assert.That(response.Data, Is.Not.Empty);
    }

    [Test, Order(4)]
    public async Task DeleteCreatedStory()
    {
        var request = new RestRequest("Story/Delete/{storyId}", Method.Delete);
        request.AddUrlSegment("storyId", storyId);

        var response = await client.ExecuteAsync<ApiResponseDTO>(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Data, Is.Not.Null);
        Assert.That(response.Data!.Msg, Is.EqualTo("Deleted successfully!"));
    }

    [Test, Order(5)]
    public async Task CreateStoryWithoutRequiredFields()
    {
        var request = new RestRequest("Story/Create", Method.Post);

        var story = new StoryDTO
        {
            Title = "",
            Description = "",
            Url = ""
        };

        request.AddJsonBody(story);

        var response = await client.ExecuteAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test, Order(6)]
    public async Task EditNonExistingStory()
    {
        var request = new RestRequest("Story/Edit/{storyId}", Method.Put);
        request.AddUrlSegment("storyId", Guid.NewGuid().ToString());

        var story = new StoryDTO
        {
            Title = "Non-existing story",
            Description = "Attempt to edit a non-existing story.",
            Url = ""
        };

        request.AddJsonBody(story);

        var response = await client.ExecuteAsync<ApiResponseDTO>(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(response.Data, Is.Not.Null);
        Assert.That(response.Data!.Msg, Is.EqualTo("No spoilers..."));
    }

    [Test, Order(7)]
    public async Task DeleteNonExistingStory()
    {
        var request = new RestRequest("Story/Delete/{storyId}", Method.Delete);
        request.AddUrlSegment("storyId", Guid.NewGuid().ToString());

        var response = await client.ExecuteAsync<ApiResponseDTO>(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(response.Data, Is.Not.Null);
        Assert.That(response.Data!.Msg, Is.EqualTo("Unable to delete this story spoiler!"));
    }


    [OneTimeTearDown]
    public void TearDown()
    {
        client?.Dispose();
    }
}
