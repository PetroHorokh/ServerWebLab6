namespace Cinema.ServiceDefaults;

public sealed record SampleMovie(
    Guid Id,
    string Title,
    string Genre,
    int ReleaseYear,
    int DurationMinutes,
    string Director,
    decimal Rating,
    string Description);

public sealed record SampleActor(
    Guid Id,
    string FirstName,
    string LastName,
    DateOnly DateOfBirth,
    string Nationality,
    string Biography);

public sealed record SampleRole(Guid MovieId, Guid ActorId, string CharacterName, bool IsLeadRole, int BillingOrder);

public static class SampleCatalog
{
    public static readonly Guid AdminId = Guid.Parse("507a1793-3e95-4d1c-8a91-e16ba148a876");

    private static readonly Guid Inception = Guid.Parse("05ed5b37-4be2-40df-864a-9dbdec2ce128");
    private static readonly Guid DarkKnight = Guid.Parse("97d75ad0-e267-430b-a12d-ef9887387601");
    private static readonly Guid Interstellar = Guid.Parse("5b4f8504-3e55-45c8-ba91-eab7dcafdfb0");
    private static readonly Guid WolfOfWallStreet = Guid.Parse("0ef028c0-8ce1-4075-9c97-d46a4db9a5ea");
    private static readonly Guid Revenant = Guid.Parse("a2174cc9-4547-42d5-b9fc-bb7eeca2428e");

    private static readonly Guid DiCaprio = Guid.Parse("81586e36-1a85-44ee-bab4-3efe80ec9bbf");
    private static readonly Guid Hardy = Guid.Parse("5ae5fa0b-cfc3-4e26-a368-d88f041608b6");
    private static readonly Guid Caine = Guid.Parse("b53a25e0-afdd-441f-9f26-372b4a59a178");
    private static readonly Guid McConaughey = Guid.Parse("5842a318-5551-46b3-9f5e-36ab00b27fce");
    private static readonly Guid Bale = Guid.Parse("04b00a37-5f6b-472d-9b2d-764e4b30cfdc");
    private static readonly Guid Ledger = Guid.Parse("af30625c-2695-4ea5-845a-7e684e31a4c6");
    private static readonly Guid Hathaway = Guid.Parse("496d822f-dd1c-41ba-ab6e-86049bdc0e93");
    private static readonly Guid Robbie = Guid.Parse("5f4a90f4-7fe3-453d-aac7-fc0888cf5ae1");
    private static readonly Guid Johansson = Guid.Parse("9953fd8c-9526-400e-af77-b0f9d8d5fcd9");
    private static readonly Guid Gosling = Guid.Parse("39d334e5-8461-47db-8531-05d54e663247");

    public static IReadOnlyList<SampleMovie> Movies { get; } =
    [
        new(Inception, "Inception", "Sci-Fi", 2010, 148, "Christopher Nolan", 8.8m,
            "A thief who steals corporate secrets through dream-sharing technology is given the inverse task of planting an idea into the mind of a CEO."),
        new(DarkKnight, "The Dark Knight", "Action", 2008, 152, "Christopher Nolan", 9.0m,
            "Batman, Lieutenant Gordon and District Attorney Harvey Dent take on the Joker, a criminal mastermind who plunges Gotham City into anarchy."),
        new(Interstellar, "Interstellar", "Sci-Fi", 2014, 169, "Christopher Nolan", 8.7m,
            "A team of explorers travels through a wormhole near Saturn in search of a new home for humanity."),
        new(WolfOfWallStreet, "The Wolf of Wall Street", "Crime", 2013, 180, "Martin Scorsese", 8.2m,
            "The rise and fall of stockbroker Jordan Belfort, whose firm built a fortune on fraud and excess."),
        new(Revenant, "The Revenant", "Adventure", 2015, 156, "Alejandro G. Iñárritu", 8.0m,
            "A frontiersman left for dead after a bear attack fights his way back through the winter wilderness to find the man who betrayed him."),
    ];

    public static IReadOnlyList<SampleActor> Actors { get; } =
    [
        new(DiCaprio, "Leonardo", "DiCaprio", new DateOnly(1974, 11, 11), "American",
            "Won the Academy Award for Best Actor for The Revenant."),
        new(Hardy, "Tom", "Hardy", new DateOnly(1977, 9, 15), "British",
            "English actor known for playing Bane, Mad Max and the Kray twins."),
        new(Caine, "Michael", "Caine", new DateOnly(1933, 3, 14), "British",
            "Two-time Academy Award winner whose career spans more than six decades."),
        new(McConaughey, "Matthew", "McConaughey", new DateOnly(1969, 11, 4), "American",
            "Won the Academy Award for Best Actor for Dallas Buyers Club."),
        new(Bale, "Christian", "Bale", new DateOnly(1974, 1, 30), "British",
            "Known for transformative roles; won an Academy Award for The Fighter."),
        new(Ledger, "Heath", "Ledger", new DateOnly(1979, 4, 4), "Australian",
            "Received a posthumous Academy Award for his performance as the Joker."),
        new(Hathaway, "Anne", "Hathaway", new DateOnly(1982, 11, 12), "American",
            "Won the Academy Award for Best Supporting Actress for Les Misérables."),
        new(Robbie, "Margot", "Robbie", new DateOnly(1990, 7, 2), "Australian",
            "Actor and producer known for I, Tonya and Barbie."),
        new(Johansson, "Scarlett", "Johansson", new DateOnly(1984, 11, 22), "American",
            "Known for Lost in Translation, Marriage Story and the Marvel films."),
        new(Gosling, "Ryan", "Gosling", new DateOnly(1980, 11, 12), "Canadian",
            "Known for Drive, La La Land and Barbie."),
    ];

    public static IReadOnlyList<SampleRole> Roles { get; } =
    [
        new(Inception, DiCaprio, "Dom Cobb", true, 1),
        new(Inception, Hardy, "Eames", false, 2),
        new(Inception, Caine, "Professor Stephen Miles", false, 3),
        new(DarkKnight, Bale, "Bruce Wayne / Batman", true, 1),
        new(DarkKnight, Ledger, "The Joker", true, 2),
        new(DarkKnight, Caine, "Alfred Pennyworth", false, 3),
        new(Interstellar, McConaughey, "Joseph Cooper", true, 1),
        new(Interstellar, Hathaway, "Dr. Amelia Brand", false, 2),
        new(Interstellar, Caine, "Professor John Brand", false, 3),
        new(WolfOfWallStreet, DiCaprio, "Jordan Belfort", true, 1),
        new(WolfOfWallStreet, Robbie, "Naomi Lapaglia", false, 2),
        new(WolfOfWallStreet, McConaughey, "Mark Hanna", false, 3),
        new(Revenant, DiCaprio, "Hugh Glass", true, 1),
        new(Revenant, Hardy, "John Fitzgerald", false, 2),
    ];
}
