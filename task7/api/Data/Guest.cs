class Guest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Session { get; set; }
    public required string Name { get; set; }
    public required string Color { get; set; }
    public GuestProfile ToProfile() => new(Id, Name, Color);
}
