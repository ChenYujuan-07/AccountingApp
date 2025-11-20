using System;
using System.Text.Json.Serialization;

namespace AccountingApp.Models;

public class LedgerEntry
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("amount")]
    public decimal Amount { get; set; }

    [JsonPropertyName("category")]
    public string Category { get; set; } = "General";

    [JsonPropertyName("recordedAt")]
    public DateTimeOffset RecordedAt { get; set; } = DateTimeOffset.Now;
}

