using Fiestack.Domain;
using Microsoft.Data.Sqlite;

namespace Fiestack.Data;

public sealed record SeedFestival(
    string Category, string Name, string Location, string Region, int? Month, string DateText,
    string History, string[] Highlights, string Why, string Status);

public static class Seed
{
    public static readonly (string Slug, string Name, string Icon, string Description)[] Categories =
    {
        ("religious", "Religious / Patron Saint", "church", "Fiestas held in honor of a patron saint or a sacred image, usually with Masses, novenas and processions."),
        ("harvest", "Harvest / Agricultural", "wheat", "Thanksgiving celebrations for crops, fruits and the farmers who grow them."),
        ("cultural", "Cultural / Indigenous", "drum", "Festivals that showcase the music, dance, weaving and rituals of indigenous and local communities."),
        ("flower-arts", "Flower & Arts", "flower-2", "Celebrations of flowers, music, theater and the visual arts."),
        ("historical", "Historical / Commemorative", "landmark", "Festivals that remember an event or a founding in local and national history."),
        ("special-event", "Special Event / Industry / Food", "party-popper", "Street parties, regattas and fiestas built around a local industry or food."),
        ("holiday", "Holiday & Christmas", "star", "Lantern parades, belen and dawn Masses of the Filipino Christmas season."),
        ("islamic", "Islamic / Muslim", "moon-star", "Major Islamic observances kept by Filipino Muslim communities nationwide."),
    };

    public static readonly string[] Regions =
    {
        "NCR",
        "CAR (Cordillera)",
        "Region III – Central Luzon",
        "Region IV-A – CALABARZON",
        "MIMAROPA",
        "Region V – Bicol",
        "Region VI – Western Visayas",
        "Region VII – Central Visayas",
        "Region IX – Zamboanga Peninsula",
        "Region X – Northern Mindanao",
        "Region XI – Davao Region",
        "Region XII – SOCCSKSARGEN",
        "Nationwide",
    };

    private const string P = Verification.Pending;
    private const string I = Verification.Incomplete;
    private const string V = Verification.ToVerify;
    private static readonly string[] None = Array.Empty<string>();

    private static SeedFestival Unknown(string category, string name, string location, string region, int? month, string dateText) =>
        new(category, name, location, region, month, dateText, V, None, V, I);

    public static readonly SeedFestival[] Festivals =
    {
        new("religious", "Sinulog", "Cebu City", "Region VII – Central Visayas", 1, "3rd Sunday",
            "Sinulog is a religious and cultural festival held in Cebu City in honor of the Santo Niño (the Child Jesus). The devotion is linked to the Santo Niño image that historical accounts say was given in Cebu in 1521 during Magellan’s expedition.",
            new[] { "Grand street dancing parade using the sinulog dance step", "Religious processions in honor of the Santo Niño", "Masses at the Basilica Minore del Santo Niño" },
            "To honor the Santo Niño and give thanks through prayer and dance.", P),
        new("religious", "Ati-Atihan", "Kalibo, Aklan", "Region VI – Western Visayas", 1, "January",
            "Ati-Atihan in Kalibo is a festival in honor of the Santo Niño. Participants traditionally darken their faces and wear tribal-style costumes, a practice commonly described as a tribute to the Ati, the indigenous people of Panay.",
            new[] { "Street dancing to drum beats", "Face painting and tribal-inspired costumes", "Religious procession honoring the Santo Niño" },
            "To honor the Santo Niño and celebrate Aklan’s community and heritage.", P),
        new("religious", "Dinagyang", "Iloilo City", "Region VI – Western Visayas", 1, "4th Sunday",
            "Dinagyang is a religious and cultural festival in Iloilo City held in honor of the Santo Niño.",
            new[] { "Tribe dance performances and competition", "Street parade with drums and costumes", "Religious activities honoring the Santo Niño" },
            "To honor the Santo Niño and showcase Ilonggo culture.", P),
        new("religious", "Feast of the Black Nazarene", "Quiapo, Manila", "NCR", 1, "Jan 9",
            "The feast centers on the Black Nazarene, a dark wooden image of Jesus Christ carrying the cross, enshrined in Quiapo Church. The January 9 Traslación recalls the transfer of the image to Quiapo.",
            new[] { "Traslación procession through the streets of Quiapo", "Devotees pulling the ropes of the image’s carriage", "Masses and vigils at Quiapo Church" },
            "Devotees give thanks and pray for healing and blessings.", P),
        new("religious", "Moriones", "Marinduque", "MIMAROPA", null, "Holy Week (Mar/Apr)",
            "The Moriones is a Holy Week tradition in Marinduque in which participants wear masks and costumes of Roman soldiers. It retells the story of Longinus, the centurion who, according to tradition, pierced the side of Christ and later converted.",
            new[] { "Masked “Moriones” walking the streets", "Retelling of the story of Longinus", "Holy Week processions" },
            "A Lenten act of devotion and penance during Holy Week.", P),
        new("religious", "Obando Fertility Rites", "Obando, Bulacan", "Region III – Central Luzon", 5, "May 17–19",
            "The Obando Fertility Rites are a street-dance devotion in Obando, Bulacan, held during the feasts of San Pascual Baylon, Santa Clara and Nuestra Señora de Salambao. Couples traditionally dance in the procession to pray for a child.",
            new[] { "Street dancing during the procession", "Three days of feasts for three patron saints", "Prayers for children and other blessings" },
            "Devotees ask the patron saints for the blessing of children.", P),
        new("religious", "Peñafrancia", "Naga City, Camarines Sur", "Region V – Bicol", 9, "September",
            "The Peñafrancia Festival in Naga City honors Our Lady of Peñafrancia, patroness of the Bicol Region. Devotees known as voyadores carry the image in procession.",
            new[] { "Traslación procession of the image", "Fluvial procession along the Naga River", "Novena Masses" },
            "To honor Our Lady of Peñafrancia, patroness of Bicol.", P),
        Unknown("religious", "Kabkaban", "Carcar City, Cebu", "Region VII – Central Visayas", 11, "Nov 25"),
        new("religious", "Hermosa Festival", "Zamboanga City", "Region IX – Zamboanga Peninsula", 10, "October",
            "The Hermosa Festival is Zamboanga City’s October celebration in honor of Nuestra Señora del Pilar, whose image is venerated at Fort Pilar.",
            new[] { "Devotion at the Fort Pilar shrine", "Parades and cultural shows (details to be verified)" },
            "To honor Our Lady of the Pillar, patroness of Zamboanga City.", P),

        new("harvest", "Pahiyas", "Lucban, Quezon", "Region IV-A – CALABARZON", 5, "May 15",
            "Pahiyas is Lucban’s thanksgiving festival held on the feast of San Isidro Labrador, patron saint of farmers. Houses are decorated with farm produce and kiping, colorful leaf-shaped rice wafers.",
            new[] { "Houses adorned with kiping and harvest produce", "Procession of San Isidro Labrador", "Local food such as Lucban longganisa" },
            "To thank San Isidro Labrador for a bountiful harvest.", P),
        new("harvest", "Carabao Festival", "Pulilan, Bulacan", "Region III – Central Luzon", 5, "May 15",
            "Held on the feast of San Isidro Labrador, the Carabao Festival in Pulilan honors the patron saint of farmers and the carabao, the farmer’s partner in the field. Decorated carabaos are paraded and made to kneel in front of the church.",
            new[] { "Parade of decorated carabaos", "Carabaos kneeling in front of the church", "Thanksgiving for farmers" },
            "To thank San Isidro Labrador and honor the carabao’s role in farming.", P),
        new("harvest", "Tinagba", "Iriga City, Camarines Sur", "Region V – Bicol", 2, "Feb 11",
            "Tinagba is a harvest thanksgiving festival in Iriga City, commonly described as an offering of the first harvest. Details to be verified with NCCA/TPB.",
            new[] { "Offering of harvest produce", "Thanksgiving activities (details to be verified)" },
            "Thanksgiving for the harvest.", P),
        Unknown("harvest", "Bonga", "Sibonga, Cebu", "Region VII – Central Visayas", 8, "Aug 9"),
        Unknown("harvest", "Ani-anihan", "Tabuelan, Cebu", "Region VII – Central Visayas", 6, "Jun 24"),
        Unknown("harvest", "Banayan", "Banaybanay, Davao Oriental", "Region XI – Davao Region", 10, "Oct 28"),
        new("harvest", "Lanzones Festival", "Camiguin", "Region X – Northern Mindanao", 10, "October",
            "The Lanzones Festival in Camiguin celebrates the island’s lanzones harvest, a sweet tropical fruit the province is known for.",
            new[] { "Street dancing in lanzones-inspired costumes", "Fresh lanzones from local growers", "Community parades" },
            "Thanksgiving for a good lanzones harvest.", P),

        new("cultural", "Kadayawan", "Davao City", "Region XI – Davao Region", 8, "August",
            "Kadayawan is Davao City’s thanksgiving festival for nature’s bounty and a celebration of the city’s indigenous peoples. The name is derived from “madayaw”, a word meaning good or beautiful.",
            new[] { "Street dancing parade", "Floral float parade", "Displays of fruits, flowers and indigenous crafts" },
            "To give thanks for the harvest and celebrate Davao’s cultural diversity.", P),
        new("cultural", "Kaamulan", "Malaybalay, Bukidnon", "Region X – Northern Mindanao", 2, "Feb–Mar",
            "Kaamulan is an ethnic cultural festival in Malaybalay City that celebrates the indigenous tribes of Bukidnon. Its name comes from a Binukid word meaning to gather.",
            new[] { "Gathering of Bukidnon’s indigenous tribes", "Traditional rituals, dances and music", "Street dancing and cultural shows" },
            "To honor and preserve the culture of Bukidnon’s indigenous peoples.", P),
        new("cultural", "T'nalak Festival", "South Cotabato", "Region XII – SOCCSKSARGEN", 7, "July",
            "The T'nalak Festival celebrates T'nalak, the abaca cloth woven by T'boli women of South Cotabato, whose designs are traditionally said to come from dreams.",
            new[] { "Street dancing inspired by T'nalak patterns", "Showcase of T'boli weaving and crafts", "Cultural performances" },
            "To honor South Cotabato’s indigenous heritage and the T'nalak weaving tradition.", P),
        Unknown("cultural", "Kamgbegu", "Lapuyan, Zamboanga del Sur", "Region IX – Zamboanga Peninsula", 10, "Oct 16"),
        new("cultural", "Kalinga Festival", "Tabuk, Kalinga", "CAR (Cordillera)", 2, "Feb 14",
            "A festival in Tabuk City that celebrates the culture of the Kalinga people. Details to be verified with NCCA/TPB.",
            None, V, I),
        Unknown("cultural", "Dalit Festival", "Tangub City, Misamis Occ.", "Region X – Northern Mindanao", 9, "Sep 25"),

        new("flower-arts", "Panagbenga", "Baguio City", "CAR (Cordillera)", 2, "February",
            "Panagbenga, also called the Baguio Flower Festival, is a month-long celebration in Baguio City. Its name is a Kankanaey term meaning “season of blooming”. It began in the 1990s, in part to lift the city’s spirits after the 1990 Luzon earthquake.",
            new[] { "Grand float parade covered in flowers", "Street dancing parade", "Session Road in Bloom" },
            "To celebrate Baguio’s flowers and the city’s recovery and creativity.", P),
        Unknown("flower-arts", "Bicol Arts Festival", "Legazpi City, Albay", "Region V – Bicol", 2, "February"),
        new("flower-arts", "Philippine International Arts Festival", "Nationwide", "Nationwide", 2, "February",
            "The Philippine International Arts Festival is held in February, which is observed as National Arts Month in the Philippines, and is associated with the National Commission for Culture and the Arts (NCCA). Details to be verified with NCCA/TPB.",
            new[] { "Performances and exhibits across the country", "Activities in many art forms (details to be verified)" },
            "To celebrate Filipino arts during National Arts Month.", P),
        new("flower-arts", "International Bamboo Organ Festival", "Las Piñas City", "NCR", 2, "February",
            "The festival centers on the Las Piñas Bamboo Organ in St. Joseph Parish Church, a church organ with pipes made mostly of bamboo, built in the early 19th century under Fr. Diego Cera.",
            new[] { "Concerts featuring the Bamboo Organ", "Classical and choral performances", "The historic St. Joseph Parish Church" },
            "To celebrate the Bamboo Organ and Philippine musical heritage.", P),

        Unknown("historical", "Halaran", "Roxas City, Capiz", "Region VI – Western Visayas", 10, "1st week"),
        new("historical", "Sandugo", "Tagbilaran, Bohol", "Region VII – Central Visayas", 7, "July",
            "Sandugo commemorates the 1565 blood compact between Datu Sikatuna of Bohol and the Spanish explorer Miguel López de Legazpi, remembered as a pact of friendship.",
            new[] { "Reenactment of the blood compact", "Street dancing and cultural shows", "Civic activities in Tagbilaran (details to be verified)" },
            "To remember the 1565 blood compact as a symbol of friendship.", P),
        Unknown("historical", "Hinugyaw", "Koronadal City", "Region XII – SOCCSKSARGEN", null, "City anniversary (verify date)"),

        new("special-event", "MassKara", "Bacolod City", "Region VI – Western Visayas", 10, "October",
            "MassKara began in Bacolod City in 1980, a difficult year marked by a slump in the sugar industry and the sinking of the MV Don Juan. Its smiling masks expressed the city’s resolve to stay hopeful; Bacolod is often called the City of Smiles.",
            new[] { "Street dancing in colorful smiling masks", "Mask and costume showcases", "Street parties and music" },
            "To celebrate resilience and the spirit of the “City of Smiles”.", P),
        new("special-event", "Paraw Regatta", "Iloilo City – Guimaras", "Region VI – Western Visayas", 2, "3rd Sunday",
            "The Paraw Regatta is a sailing race of paraw, traditional Visayan outrigger sailboats, across the Iloilo Strait between Iloilo City and Guimaras.",
            new[] { "Race of traditional paraw sailboats", "Beach-side activities (details to be verified)" },
            "To keep the traditional paraw sailing heritage alive.", P),
        Unknown("special-event", "Taytay Hamaka", "Taytay, Rizal", "Region IV-A – CALABARZON", 2, "Feb 10–16"),
        new("special-event", "Higantes Festival", "Angono, Rizal", "Region IV-A – CALABARZON", 11, "November",
            "Angono’s Higantes Festival features higantes, giant papier-mâché figures paraded through the streets. It is held around the feast of San Clemente, the town’s patron saint.",
            new[] { "Parade of giant papier-mâché figures", "Procession honoring San Clemente", "Showcase of Angono’s artists" },
            "To honor San Clemente and celebrate Angono’s artistry.", P),
        new("special-event", "Parada ng Lechon", "Balayan, Batangas", "Region IV-A – CALABARZON", 6, "Jun 24",
            "Balayan’s Parada ng Lechon is held on June 24, the feast of St. John the Baptist. Roasted pigs (lechon), often dressed in costumes, are paraded through the town.",
            new[] { "Parade of dressed-up lechon", "Water dousing in honor of St. John the Baptist", "Community feasting" },
            "To celebrate the feast of St. John the Baptist.", P),
        new("special-event", "Tuna Festival", "General Santos City", "Region XII – SOCCSKSARGEN", 9, "September",
            "The Tuna Festival celebrates General Santos City’s tuna industry; the city is widely known as the Tuna Capital of the Philippines.",
            new[] { "Street parade and floats", "Tuna dishes and seafood", "Showcase of the fishing industry" },
            "To celebrate the tuna industry that sustains the city.", P),

        new("holiday", "Giant Lantern Festival", "San Fernando, Pampanga", "Region III – Central Luzon", 12, "Before Christmas Eve",
            "The Giant Lantern Festival (Ligligan Parul) in the City of San Fernando showcases giant parols lit by thousands of bulbs that flash in patterns. The city is known as the Christmas Capital of the Philippines.",
            new[] { "Competition of giant lanterns", "Light patterns that dance to music", "Kapampangan parol-making craftsmanship" },
            "To celebrate Christmas through Kapampangan lantern-making.", P),
        new("holiday", "Belenismo sa Tarlac", "Tarlac City", "Region III – Central Luzon", 12, "Dec–Jan",
            "Belenismo sa Tarlac is a Christmas tradition of belen (nativity scene) making, with displays and competitions across Tarlac.",
            new[] { "Belen (nativity scene) displays", "Belen-making competition", "Christmas exhibits around the province" },
            "To keep the Nativity at the center of the Christmas season.", P),
        new("holiday", "Simbang Gabi", "Nationwide", "Nationwide", 12, "Dec 16–24",
            "Simbang Gabi is the Filipino Catholic tradition of nine dawn or evening Masses from December 16 to 24, leading up to Christmas.",
            new[] { "Nine Masses before Christmas", "Bibingka and puto bumbong after Mass", "Parol-lit churches" },
            "A novena of Masses in preparation for Christmas.", P),
        new("holiday", "UP Lantern Parade", "Quezon City", "NCR", 12, "December",
            "The UP Lantern Parade is a yearly tradition at the University of the Philippines Diliman, where colleges and offices parade lanterns and floats around the campus before the Christmas break.",
            new[] { "Parade of lanterns made by UP colleges", "Floats and performances", "Campus-wide Christmas celebration" },
            "To celebrate Christmas as a university community.", P),

        new("islamic", "Eid'l Fitr", "Nationwide", "Nationwide", null, "Moves yearly",
            "Eid'l Fitr marks the end of Ramadan, the Islamic month of fasting. It is a national holiday in the Philippines, and its date follows the Islamic lunar calendar.",
            new[] { "Congregational Eid prayers", "Charity for those in need", "Family visits and shared meals" },
            "To give thanks at the end of the month of fasting.", P),
        new("islamic", "Eid'l Adha", "Nationwide", "Nationwide", null, "Moves yearly",
            "Eid'l Adha, the Feast of Sacrifice, remembers the Prophet Ibrahim’s obedience to God. It falls during the Hajj pilgrimage season and is a national holiday in the Philippines.",
            new[] { "Eid prayers", "Sacrifice of an animal, with meat shared with family and the poor", "Family gatherings" },
            "To honor faith, obedience and sharing with others.", P),
        new("islamic", "Mawlid (Maulid un-Nabi)", "Nationwide", "Nationwide", null, "Moves yearly",
            "Mawlid, or Maulid un-Nabi, observes the birth of the Prophet Muhammad. Its date follows the Islamic lunar calendar.",
            new[] { "Prayers and recitations", "Religious gatherings and lectures", "Community meals" },
            "To remember the life and teachings of the Prophet Muhammad.", P),
    };

    public static void Run(SqliteConnection conn, SqliteTransaction tx)
    {
        var now = FiestackDb.Now();
        var categoryIds = new Dictionary<string, long>();
        for (int i = 0; i < Categories.Length; i++)
        {
            var c = Categories[i];
            FiestackDb.Exec(conn, tx,
                "INSERT INTO categories (slug, name, description, icon, sort_order, created_at, updated_at) VALUES ($s, $n, $d, $i, $o, $t, $t)",
                ("$s", c.Slug), ("$n", c.Name), ("$d", c.Description), ("$i", c.Icon), ("$o", i + 1), ("$t", now));
            categoryIds[c.Slug] = FiestackDb.Scalar<long>(conn, tx, "SELECT last_insert_rowid()");
        }

        var regionIds = new Dictionary<string, long>();
        for (int i = 0; i < Regions.Length; i++)
        {
            FiestackDb.Exec(conn, tx, "INSERT INTO regions (name, sort_order, created_at, updated_at) VALUES ($n, $o, $t, $t)",
                ("$n", Regions[i]), ("$o", i + 1), ("$t", now));
            regionIds[Regions[i]] = FiestackDb.Scalar<long>(conn, tx, "SELECT last_insert_rowid()");
        }

        var order = new Dictionary<string, int>();
        foreach (var f in Festivals)
        {
            order[f.Category] = order.TryGetValue(f.Category, out var n) ? n + 1 : 1;
            FiestackDb.Exec(conn, tx,
                """
                INSERT INTO festivals (category_id, region_id, name, city_province, month_no, date_text, history, highlights,
                                       why_celebrated, image_path, source, verification_status, sort_order, created_at, updated_at)
                VALUES ($c, $r, $n, $l, $m, $d, $h, $hl, $w, NULL, $src, $v, $o, $t, $t)
                """,
                ("$c", categoryIds[f.Category]), ("$r", regionIds[f.Region]), ("$n", f.Name), ("$l", f.Location),
                ("$m", f.Month), ("$d", f.DateText), ("$h", f.History), ("$hl", string.Join("\n", f.Highlights)),
                ("$w", f.Why), ("$src", Verification.DefaultSource), ("$v", f.Status), ("$o", order[f.Category]), ("$t", now));
        }
    }
}
