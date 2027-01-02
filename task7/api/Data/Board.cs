class Board
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public Guid OwnerId { get; set; }
    public Guest Owner { get; set; } = null!;
    public Rights Access { get; set; }
    public string? Recovery { get; set; }
    public DateTime? Expires { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Updated { get; set; } = DateTime.UtcNow;
    public List<Page> Pages { get; } = [];
    public List<Member> Members { get; } = [];

    public Member? Find(Guid guest) => Members.Find(m => m.GuestId == guest);

    public Rights For(Guid guest)
    {
        if (OwnerId == guest)
            return Rights.All;

        var member = Find(guest);
        return member?.Access ?? Access;
    }
}
