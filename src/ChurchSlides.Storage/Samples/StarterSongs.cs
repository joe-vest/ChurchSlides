namespace ChurchSlides.Storage.Samples;

/// <summary>
/// The sample Library's songs, all public domain (C11.6 decision 4): words and music published before 1900, or by people who
/// died before 1940. Checked 2026-12-17 and 2026-12-30. Where a hymnal's later wording has no clear source, these are the older words.
/// </summary>
internal static class StarterSongs
{
    /// <summary>A song: slides are separated by an empty line, and each starts with its Slide title in square brackets.</summary>
    internal sealed record Song(int Number, string Title, string Authors, string Text);

    private const string AndCanItBeChorus = """
        [Chorus]
        Amazing love! How can it be
        That Thou, my God, shouldst die for me?
        """;

    private const string LeaningChorus = """
        [Chorus]
        Leaning, leaning,
        Safe and secure from all alarms;
        Leaning, leaning,
        Leaning on the everlasting arms.
        """;

    private const string AdoreHim = """
        [Chorus]
        O come, let us adore Him,
        O come, let us adore Him,
        O come, let us adore Him,
        Christ the Lord!
        """;

    private const string HarkChorus = """
        [Chorus]
        Hark! the herald angels sing,
        "Glory to the newborn King!"
        """;

    internal static readonly Song[] Hymns =
    [
        new(100, "A Mighty Fortress Is Our God", "Martin Luther, 1529, translated by Frederick H. Hedge, 1853; music by Martin Luther, 1529", """
            [Verse 1]
            A mighty fortress is our God,
            A bulwark never failing;
            Our helper He, amid the flood
            Of mortal ills prevailing.

            [Verse 1]
            For still our ancient foe
            Doth seek to work us woe;
            His craft and power are great,
            And, armed with cruel hate,
            On earth is not his equal.

            [Verse 2]
            Did we in our own strength confide,
            Our striving would be losing;
            Were not the right Man on our side,
            The Man of God's own choosing.

            [Verse 2]
            Dost ask who that may be?
            Christ Jesus, it is He;
            Lord Sabaoth His name,
            From age to age the same,
            And He must win the battle.

            [Verse 3]
            And though this world, with devils filled,
            Should threaten to undo us,
            We will not fear, for God hath willed
            His truth to triumph through us.

            [Verse 3]
            The Prince of Darkness grim,
            We tremble not for him;
            His rage we can endure,
            For lo! his doom is sure,
            One little word shall fell him.

            [Verse 4]
            That word above all earthly powers,
            No thanks to them, abideth;
            The Spirit and the gifts are ours
            Through Him who with us sideth.

            [Verse 4]
            Let goods and kindred go,
            This mortal life also;
            The body they may kill:
            God's truth abideth still,
            His kingdom is forever.
            """),
        new(101, "All Creatures of Our God and King", "St. Francis of Assisi, 1225, translated by William H. Draper; music from Geistliche Kirchengesäng, 1623", """
            [Verse 1]
            All creatures of our God and King,
            Lift up your voice and with us sing
            Alleluia, Alleluia!
            Thou burning sun with golden beam,
            Thou silver moon with softer gleam,
            O praise Him, O praise Him,
            Alleluia, Alleluia, Alleluia!

            [Verse 2]
            Thou rushing wind that art so strong,
            Ye clouds that sail in heaven along,
            O praise Him, Alleluia!
            Thou rising morn, in praise rejoice,
            Ye lights of evening, find a voice;
            O praise Him, O praise Him,
            Alleluia, Alleluia, Alleluia!

            [Verse 3]
            Thou flowing water, pure and clear,
            Make music for thy Lord to hear,
            Alleluia, Alleluia!
            Thou fire so masterful and bright,
            That givest man both warmth and light,
            O praise Him, O praise Him,
            Alleluia, Alleluia, Alleluia!

            [Verse 4]
            Dear mother earth, who day by day
            Unfoldest blessings on our way,
            O praise Him, Alleluia!
            The flowers and fruits that in thee grow,
            Let them His glory also show;
            O praise Him, O praise Him,
            Alleluia, Alleluia, Alleluia!

            [Verse 5]
            And all ye men of tender heart,
            Forgiving others, take your part,
            O sing ye, Alleluia!
            Ye who long pain and sorrow bear,
            Praise God and on Him cast your care;
            O praise Him, O praise Him,
            Alleluia, Alleluia, Alleluia!

            [Verse 6]
            And thou, most kind and gentle death,
            Waiting to hush our latest breath,
            O praise Him, Alleluia!
            Thou leadest home the child of God,
            And Christ our Lord the way hath trod;
            O praise Him, O praise Him,
            Alleluia, Alleluia, Alleluia!

            [Verse 7]
            Let all things their Creator bless,
            And worship Him in humbleness,
            O praise Him, Alleluia!
            Praise, praise the Father, praise the Son,
            And praise the Spirit, Three in One;
            O praise Him, O praise Him,
            Alleluia, Alleluia, Alleluia!
            """),
        new(102, "Amazing Grace", "John Newton, 1779; last verse anonymous; music from Virginia Harmony, 1831", """
            [Verse 1]
            Amazing grace! How sweet the sound
            That saved a wretch like me!
            I once was lost, but now am found;
            Was blind, but now I see.

            [Verse 2]
            'Twas grace that taught my heart to fear,
            And grace my fears relieved;
            How precious did that grace appear
            The hour I first believed.

            [Verse 3]
            The Lord has promised good to me,
            His word my hope secures;
            He will my shield and portion be
            As long as life endures.

            [Verse 4]
            Through many dangers, toils and snares,
            I have already come;
            'Tis grace hath brought me safe thus far,
            And grace will lead me home.

            [Verse 5]
            When we've been there ten thousand years,
            Bright shining as the sun,
            We've no less days to sing God's praise
            Than when we first begun.
            """),
        new(103, "Come, Thou Almighty King", "Anonymous, about 1757; music by Felice de Giardini, 1769", """
            [Verse 1]
            Come, Thou Almighty King,
            Help us Thy name to sing,
            Help us to praise;
            Father, all-glorious,
            O'er all victorious,
            Come and reign over us,
            Ancient of Days.

            [Verse 2]
            Come, Thou Incarnate Word,
            Gird on Thy mighty sword,
            Our prayer attend;
            Come, and Thy people bless,
            And give Thy word success;
            Spirit of holiness,
            On us descend.

            [Verse 3]
            Come, Holy Comforter,
            Thy sacred witness bear
            In this glad hour;
            Thou who almighty art,
            Now rule in every heart,
            And ne'er from us depart,
            Spirit of power.

            [Verse 4]
            To the great One in Three
            The highest praises be,
            Hence evermore;
            His sovereign majesty
            May we in glory see,
            And to eternity
            Love and adore.
            """),
        new(104, "Crown Him with Many Crowns", "Matthew Bridges, 1851, and Godfrey Thring, 1874; music by George J. Elvey, 1868", """
            [Verse 1]
            Crown Him with many crowns,
            The Lamb upon His throne;
            Hark! how the heavenly anthem drowns
            All music but its own.
            Awake, my soul, and sing
            Of Him who died for thee,
            And hail Him as thy matchless King
            Through all eternity.

            [Verse 2]
            Crown Him the Lord of life,
            Who triumphed o'er the grave,
            And rose victorious in the strife
            For those He came to save;
            His glories now we sing,
            Who died and rose on high,
            Who died eternal life to bring,
            And lives that death may die.

            [Verse 3]
            Crown Him the Lord of love;
            Behold His hands and side,
            Rich wounds, yet visible above,
            In beauty glorified.
            No angel in the sky
            Can fully bear that sight,
            But downward bends his burning eye
            At mysteries so bright.

            [Verse 4]
            Crown Him the Lord of years,
            The Potentate of time,
            Creator of the rolling spheres,
            Ineffably sublime.
            All hail, Redeemer, hail!
            For Thou hast died for me;
            Thy praise shall never, never fail
            Throughout eternity.
            """),
        new(105, "Doxology", "Thomas Ken, 1674; music from the Genevan Psalter, 1551", """
            [Doxology]
            Praise God, from whom all blessings flow;
            Praise Him, all creatures here below;
            Praise Him above, ye heavenly host;
            Praise Father, Son, and Holy Ghost.
            """),
        new(106, "How Firm a Foundation", "\"K.\" in Rippon's Selection, 1787; music from Funk's Compilation, 1832", """
            [Verse 1]
            How firm a foundation, ye saints of the Lord,
            Is laid for your faith in His excellent word!
            What more can He say than to you He hath said,
            To you who for refuge to Jesus have fled?

            [Verse 2]
            "Fear not, I am with thee; O be not dismayed,
            For I am thy God, and will still give thee aid;
            I'll strengthen thee, help thee, and cause thee to stand,
            Upheld by My righteous, omnipotent hand.

            [Verse 3]
            "When through the deep waters I call thee to go,
            The rivers of sorrow shall not overflow;
            For I will be with thee, thy troubles to bless,
            And sanctify to thee thy deepest distress.

            [Verse 4]
            "When through fiery trials thy pathway shall lie,
            My grace, all-sufficient, shall be thy supply;
            The flame shall not hurt thee; I only design
            Thy dross to consume, and thy gold to refine.

            [Verse 5]
            "The soul that on Jesus hath leaned for repose
            I will not, I will not desert to his foes;
            That soul, though all hell should endeavor to shake,
            I'll never, no, never, no, never forsake!"
            """),
    ];

    internal static readonly Song[] Worship =
    [
        new(110, "Alas! and Did My Savior Bleed", "Isaac Watts, 1707; music by Hugh Wilson, about 1800", """
            [Verse 1]
            Alas! and did my Savior bleed,
            And did my Sovereign die?
            Would He devote that sacred head
            For such a worm as I?

            [Verse 2]
            Was it for crimes that I had done
            He groaned upon the tree?
            Amazing pity! grace unknown!
            And love beyond degree!

            [Verse 3]
            Well might the sun in darkness hide,
            And shut his glories in,
            When Christ, the mighty Maker, died
            For man, the creature's sin.

            [Verse 4]
            Thus might I hide my blushing face
            While His dear cross appears;
            Dissolve my heart in thankfulness,
            And melt my eyes to tears.

            [Verse 5]
            But drops of grief can ne'er repay
            The debt of love I owe;
            Here, Lord, I give myself away,
            'Tis all that I can do.
            """),
        new(111, "And Can It Be", "Charles Wesley, 1738; music by Thomas Campbell, 1825", $"""
            [Verse 1]
            And can it be that I should gain
            An interest in the Savior's blood?
            Died He for me, who caused His pain?
            For me, who Him to death pursued?
            Amazing love! How can it be
            That Thou, my God, shouldst die for me?

            {AndCanItBeChorus}

            [Verse 2]
            He left His Father's throne above,
            So free, so infinite His grace;
            Emptied Himself of all but love,
            And bled for Adam's helpless race.
            'Tis mercy all, immense and free,
            For, O my God, it found out me!

            {AndCanItBeChorus}

            [Verse 3]
            Long my imprisoned spirit lay
            Fast bound in sin and nature's night;
            Thine eye diffused a quickening ray;
            I woke, the dungeon flamed with light;
            My chains fell off, my heart was free,
            I rose, went forth, and followed Thee.

            {AndCanItBeChorus}

            [Verse 4]
            No condemnation now I dread;
            Jesus, and all in Him, is mine!
            Alive in Him, my living Head,
            And clothed in righteousness divine,
            Bold I approach the eternal throne,
            And claim the crown, through Christ my own.

            {AndCanItBeChorus}
            """),
        new(112, "Come, Thou Fount of Every Blessing", "Robert Robinson, 1758; music from Wyeth's Repository of Sacred Music, 1813", """
            [Verse 1]
            Come, Thou Fount of every blessing,
            Tune my heart to sing Thy grace;
            Streams of mercy, never ceasing,
            Call for songs of loudest praise.
            Teach me some melodious sonnet,
            Sung by flaming tongues above;
            Praise the mount! I'm fixed upon it,
            Mount of Thy redeeming love.

            [Verse 2]
            Here I raise my Ebenezer;
            Hither by Thy help I'm come;
            And I hope, by Thy good pleasure,
            Safely to arrive at home.
            Jesus sought me when a stranger,
            Wandering from the fold of God;
            He, to rescue me from danger,
            Interposed His precious blood.

            [Verse 3]
            O to grace how great a debtor
            Daily I'm constrained to be!
            Let Thy goodness, like a fetter,
            Bind my wandering heart to Thee.
            Prone to wander, Lord, I feel it,
            Prone to leave the God I love;
            Here's my heart, O take and seal it,
            Seal it for Thy courts above.
            """),
        new(113, "Leaning on the Everlasting Arms", "Elisha A. Hoffman, 1887; music by Anthony J. Showalter, 1887", $"""
            [Verse 1]
            What a fellowship, what a joy divine,
            Leaning on the everlasting arms;
            What a blessedness, what a peace is mine,
            Leaning on the everlasting arms.

            {LeaningChorus}

            [Verse 2]
            O how sweet to walk in this pilgrim way,
            Leaning on the everlasting arms;
            O how bright the path grows from day to day,
            Leaning on the everlasting arms.

            {LeaningChorus}

            [Verse 3]
            What have I to dread, what have I to fear,
            Leaning on the everlasting arms?
            I have blessed peace with my Lord so near,
            Leaning on the everlasting arms.

            {LeaningChorus}
            """),
    ];

    internal static readonly Song[] Christmas =
    [
        new(120, "Angels from the Realms of Glory", "James Montgomery, 1816; music by Henry Smart, 1867", """
            [Verse 1]
            Angels from the realms of glory,
            Wing your flight o'er all the earth;
            Ye who sang creation's story,
            Now proclaim Messiah's birth:
            Come and worship, come and worship,
            Worship Christ, the newborn King.

            [Verse 2]
            Shepherds in the field abiding,
            Watching o'er your flocks by night,
            God with man is now residing,
            Yonder shines the infant Light:
            Come and worship, come and worship,
            Worship Christ, the newborn King.

            [Verse 3]
            Sages, leave your contemplations,
            Brighter visions beam afar;
            Seek the great Desire of nations,
            Ye have seen His natal star:
            Come and worship, come and worship,
            Worship Christ, the newborn King.

            [Verse 4]
            Saints before the altar bending,
            Watching long in hope and fear,
            Suddenly the Lord, descending,
            In His temple shall appear:
            Come and worship, come and worship,
            Worship Christ, the newborn King.
            """),
        new(121, "Hark! the Herald Angels Sing", "Charles Wesley, 1739, altered by George Whitefield, 1753; music by Felix Mendelssohn, 1840", $"""
            [Verse 1]
            Hark! the herald angels sing,
            "Glory to the newborn King;
            Peace on earth, and mercy mild,
            God and sinners reconciled!"
            Joyful, all ye nations, rise,
            Join the triumph of the skies;
            With the angelic host proclaim,
            "Christ is born in Bethlehem!"

            {HarkChorus}

            [Verse 2]
            Christ, by highest heaven adored,
            Christ, the everlasting Lord,
            Late in time behold Him come,
            Offspring of a virgin's womb.
            Veiled in flesh the Godhead see;
            Hail the incarnate Deity,
            Pleased as man with men to dwell,
            Jesus, our Emmanuel!

            {HarkChorus}

            [Verse 3]
            Hail the heaven-born Prince of Peace!
            Hail the Sun of Righteousness!
            Light and life to all He brings,
            Risen with healing in His wings.
            Mild He lays His glory by,
            Born that man no more may die,
            Born to raise the sons of earth,
            Born to give them second birth.

            {HarkChorus}
            """),
        new(122, "Joy to the World", "Isaac Watts, 1719; music arranged by Lowell Mason, 1839", """
            [Verse 1]
            Joy to the world! the Lord is come;
            Let earth receive her King;
            Let every heart prepare Him room,
            And heaven and nature sing,
            And heaven and nature sing,
            And heaven, and heaven and nature sing.

            [Verse 2]
            Joy to the earth! the Savior reigns;
            Let men their songs employ;
            While fields and floods, rocks, hills and plains
            Repeat the sounding joy,
            Repeat the sounding joy,
            Repeat, repeat the sounding joy.

            [Verse 3]
            No more let sins and sorrows grow,
            Nor thorns infest the ground;
            He comes to make His blessings flow
            Far as the curse is found,
            Far as the curse is found,
            Far as, far as the curse is found.

            [Verse 4]
            He rules the world with truth and grace,
            And makes the nations prove
            The glories of His righteousness,
            And wonders of His love,
            And wonders of His love,
            And wonders, wonders of His love.
            """),
        new(123, "O Come, All Ye Faithful", "John Francis Wade, about 1743, translated by Frederick Oakeley, 1841; music by John Francis Wade", $"""
            [Verse 1]
            O come, all ye faithful,
            Joyful and triumphant,
            O come ye, O come ye to Bethlehem;
            Come and behold Him,
            Born the King of angels;

            {AdoreHim}

            [Verse 2]
            God of God,
            Light of Light,
            Lo! He abhors not the virgin's womb;
            Very God,
            Begotten, not created;

            {AdoreHim}

            [Verse 3]
            Sing, choirs of angels,
            Sing in exultation,
            Sing, all ye citizens of heaven above:
            Glory to God
            In the highest;

            {AdoreHim}

            [Verse 4]
            Yea, Lord, we greet Thee,
            Born this happy morning;
            Jesus, to Thee be glory given;
            Word of the Father,
            Now in flesh appearing;

            {AdoreHim}
            """),
    ];
}
