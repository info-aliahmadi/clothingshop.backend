using System.Text.Json;
using System.Text.Json.Serialization;

namespace Hydra.Common.Core.Models
{
    /// <summary>
    /// Request payload for deleting a backup; accepts either string, GUID, or numeric IDs.
    /// </summary>
    public class DeleteDatabaseBackupRequest
    {
        [JsonPropertyName("id")]
        public JsonElement? Id { get; set; }

        public string GetIdString()
        {
            if (Id is null) return string.Empty;

            var el = Id.Value;
            return el.ValueKind switch
            {
                JsonValueKind.String => el.GetString() ?? string.Empty,
                JsonValueKind.Number => el.GetRawText(),
                _ => el.ToString()
            };
        }
    }
}
