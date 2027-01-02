class Activity
{
    public long Id { get; set; }
    public Guid BoardId { get; set; }
    public Guid GuestId { get; set; }
    public Guest Guest { get; set; } = null!;
    public Guid? PageId { get; set; }
    public string? PageName { get; set; }
    public string? Element { get; set; }
    public required string Title { get; set; }
    public DateTime At { get; set; } = DateTime.UtcNow;
}
