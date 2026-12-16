using System.ComponentModel.DataAnnotations;

namespace SimpleChat.Models;

public class SimpleChatOptions
{
    public const string SectionName = "SimpleChat";

    [Required, MinLength(3)]
    public string Title { get; set; } = string.Empty;

    [Range(1, 100)]
    public int PageSize { get; set; } = 5;

    public int MaxNameLength { get; set; } = 50;
    public int OnlineTimeoutSeconds { get; set; } = 120;
}