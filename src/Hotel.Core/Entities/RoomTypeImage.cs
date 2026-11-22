#nullable enable

using System;

namespace Hotel.Core.Entities;

public class RoomTypeImage
{
    public int Id { get; set; }
    public int RoomTypeId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public byte[] Content { get; set; } = Array.Empty<byte>();
    public bool IsMain { get; set; }
    public DateTime CreatedAt { get; set; }
}
