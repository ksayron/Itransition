class Member
{
    public Guid BoardId { get; set; }
    public Guid GuestId { get; set; }
    public Guest Guest { get; set; } = null!;
    public Rights? Access { get; set; }
    public bool Pending { get; set; }
    public DateTime? Visited { get; set; }
}
