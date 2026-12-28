using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FacilityHub.IntegrationTests.Infrastructure;

/// <summary>A registered account together with a client that sends its bearer token.</summary>
public sealed record ApiUser(Guid Id, string EmailAddress, string Password, HttpClient Client);

public static class HttpExtensions
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static Task<HttpResponseMessage> SendJsonAsync(this HttpClient client, HttpMethod method, string path,
        object? body = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (body is not null)
            request.Content = JsonContent.Create(body, body.GetType(), options: JsonOptions);

        return client.SendAsync(request);
    }

    public static Task<HttpResponseMessage> PostAsync(this ApiUser user, string path, object? body = null) =>
        user.Client.SendJsonAsync(HttpMethod.Post, path, body);

    public static Task<HttpResponseMessage> PutAsync(this ApiUser user, string path, object body) =>
        user.Client.SendJsonAsync(HttpMethod.Put, path, body);

    public static Task<HttpResponseMessage> PatchAsync(this ApiUser user, string path, object? body = null) =>
        user.Client.SendJsonAsync(HttpMethod.Patch, path, body);

    public static Task<HttpResponseMessage> GetAsync(this ApiUser user, string path) => user.Client.GetAsync(path);

    public static Task<HttpResponseMessage> DeleteAsync(this ApiUser user, string path) =>
        user.Client.DeleteAsync(path);

    public static Task<HttpResponseMessage> UploadAsync(this ApiUser user, string path, string fileName,
        string type = "Other", byte[]? content = null)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(type), "Type" },
            { new ByteArrayContent(content ?? [1, 2, 3]), "File", fileName }
        };

        return user.Client.PostAsync(path, form);
    }

    /// <summary>Checks the status code and returns the JSON body as it was sent over the wire.</summary>
    public static async Task<JsonElement> JsonAsync(this Task<HttpResponseMessage> pending, int expectedStatus)
    {
        using var response = await pending;
        var body = await response.Content.ReadAsStringAsync();

        if ((int)response.StatusCode != expectedStatus)
            Ensure.Fail($"Expected status {expectedStatus} but got {(int)response.StatusCode}. Body: {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    public static async Task StatusAsync(this Task<HttpResponseMessage> pending, int expectedStatus)
    {
        using var response = await pending;
        var body = await response.Content.ReadAsStringAsync();

        if ((int)response.StatusCode != expectedStatus)
            Ensure.Fail($"Expected status {expectedStatus} but got {(int)response.StatusCode}. Body: {body}");
    }

    public static async Task MessageAsync(this Task<HttpResponseMessage> pending, int expectedStatus, string message)
    {
        var body = await pending.JsonAsync(expectedStatus);
        body.Text("message").Must().Be(message);
    }

    /// <summary>Checks for a 412 response and returns the names of the fields that failed validation.</summary>
    public static async Task<string[]> InvalidFieldsAsync(this Task<HttpResponseMessage> pending)
    {
        var body = await pending.JsonAsync(412);
        return body.GetProperty("errors").EnumerateObject().Select(x => x.Name).Order().ToArray();
    }

    public static string? Text(this JsonElement element, string property) => element.GetProperty(property).GetString();

    public static Guid Id(this JsonElement element) => element.GetProperty("id").GetGuid();

    public static Guid[] Ids(this JsonElement array) => array.EnumerateArray().Select(x => x.Id()).ToArray();

    public static Guid[] ItemIds(this JsonElement page) => page.GetProperty("items").Ids();
}
