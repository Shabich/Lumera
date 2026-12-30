namespace Lumera.Core;

/// <summary>
/// Les lieux que l'on visite : le parvis et son île, la racine de pierre et son escalier tournant,
/// la salle de l'autel et ses galeries, la salle des plumes, les pavillons de la couronne et l'échelle du vent.
/// </summary>
internal sealed partial class SeilDesign
{
    /// <summary>Le sol de la salle des plumes, sous le parvis.</summary>
    public const int CryptFloor = -8;
    /// <summary>Le sol du petit parvis au pied de la racine, sur l'île.</summary>
    private const int GardenFloor = -Lift + 3;
    /// <summary>La salle de l'autel : son centre, et ses murs à ±Half.</summary>
    private const int HallZ = -6, Half = 11, RoofY = 10;

    public static readonly (int X, int Y, int Z) Altar = (0, 2, -12);

    /// <summary>Les coffres : leur place et ce qu'ils gardent.</summary>
    public static readonly (int X, int Y, int Z, (int Item, int Count)[] Loot)[] Chests =
    [
        (-8, CryptFloor + 1, -14, [(Items.ReliqueSeil, 1), ((int)Block.Lunargent, 6), ((int)Block.Cristal, 4)]),
        (8, CryptFloor + 1, -14, [((int)Block.CristalAzur, 6), ((int)Block.AmbreBraise, 8)]),
        (-6, 6, -14, [((int)Block.Cristal, 3), ((int)Block.Lanterne, 4)]),
        (42, 2, 19, [(Items.Duvet, 8), (Items.Plume, 6)]),
        (-43, 2, 19, [((int)Block.Lunargent, 5), ((int)Block.Cristal, 2)]),
        (43, 6, -23, [(Items.Galette, 4), (Items.Baie, 6)]),
        (0, 16, -50, [((int)Block.Lunargent, 8), (Items.Plume, 10), ((int)Block.CristalAzur, 4)]),
    ];

    // ----- Le parvis -----

    private void Terrace()
    {
        Islet(0, 0, 0, 22, 13, 200);
        for (var z = -21; z <= 21; z++)
        for (var x = -21; x <= 21; x++)
        {
            var d = x * x + z * z;
            if (d > 21 * 21) continue;
            var a = Math.Min(Math.Abs(x), Math.Abs(z));
            var b = Math.Max(Math.Abs(x), Math.Abs(z));
            // Une grande rose des vents sur le dallage.
            var piece = d > 20 * 20 ? K(Canyon, "Frise")
                : d is >= 17 * 17 and < 18 * 18 ? K(Mer, "Mosaïque")
                : a == 0 || b - a <= 1 && d < 15 * 15 ? K(Canyon, "Pierre polie")
                : a * 3 < b && d < 17 * 17 ? K(Ciel, "Mosaïque")
                : (x + z + 64) % 6 == 0 || (x - z + 64) % 6 == 0 ? K(Ciel, "Pierre polie") : K(Ciel, "Grandes dalles");
            Set(x, 0, z, piece);
            for (var y = 1; y <= 5; y++) Set(x, y, z, Block.Air);
            // Le garde-corps, ouvert aux trois ponts.
            var bridge = z > 0 && (Math.Abs(x) <= 3 || Math.Abs(Math.Abs(x) * 22 - z * 39) <= 150);
            if (d > 20 * 20 && !bridge)
            {
                Set(x, 1, z, K(Ciel, "Balustrade"));
                if (Noise.Hash(Seed + 30, x, 1, z) % 9 == 0)
                {
                    Set(x, 1, z, K(Ciel, "Socle de colonne"));
                    Set(x, 2, z, K(Ciel, "Brasero"));
                }
            }
        }
        // Les lampadaires de l'allée et les jardinières.
        foreach (var (x, z) in ((int, int)[])[(-5, 9), (5, 9), (-5, 16), (5, 16), (-15, 0), (15, 0), (-14, 8), (14, 8)])
        {
            Set(x, 1, z, K(Ciel, "Poteau"));
            Set(x, 2, z, K(Ciel, "Poteau"));
            Set(x, 3, z, K(Ciel, "Lampadaire"));
        }
        foreach (var s in (int[])[-1, 1])
        {
            for (var z = 9; z <= 13; z += 2)
                Set(s * 9, 1, z, K(Ciel, "Jardinière", East));
            Set(s * 9, 1, 11, K(Ciel, "Banc", s > 0 ? East : West));
            Tree(s * 17, 0, -7, 6, Block.FeuillageRose);
        }
    }

    // ----- La racine de pierre et l'escalier tournant -----

    private void Root()
    {
        // La colonne de roche qui lie le sanctuaire à son île, évasée en racines.
        for (var y = -Lift - 8; y <= -2; y++)
        for (var z = -14; z <= 14; z++)
        for (var x = -14; x <= 14; x++)
        {
            var flare = y < GardenFloor ? (GardenFloor - y) * 0.6 : y > -12 ? (y + 12) * 0.5 : 0;
            var rib = Math.Abs(((Turn(x, z) * 5 + y * 0.09) % 2 + 2) % 2 - 1);
            var r = 6.4 + flare + rib * 1.8 + (Noise.Value3(Seed + 31, x, y, z, 4) - 32768) / 26000.0;
            if (x * x + z * z <= r * r)
            {
                var rock = Stone(x, y, z);
                Set(x, y, z, rib > 0.8 && y >= GardenFloor - 1 ? Block.RacineAncienne : rock == Block.Feuillage ? Block.Mousse : rock);
            }
        }
        // Le petit parvis du jardin : des gradins ronds qui se fondent dans l'herbe de l'île.
        for (var z = -18; z <= 18; z++)
        for (var x = -18; x <= 18; x++)
        {
            var d = Math.Sqrt(x * x + z * z);
            if (d > 17.5 || d <= 8 && z <= 3) continue;
            var half = 2 * (GardenFloor + 1) - Math.Max(0, (int)Math.Ceiling(d - 11));
            var odd = (half & 1) != 0;
            var y = odd ? (half - 1) / 2 : half / 2 - 1;
            Set(x, y, z, odd ? K(Vallees, "Dalle (pierre polie)") : d is > 9 and < 10.5 ? K(Canyon, "Frise") : K(Brume, "Grandes dalles"));
            for (var under = y - 1; under >= -Lift - 4; under--) Set(x, under, z, under > y - 2 ? Block.Terre : Stone(x, under, z));
            if (d < 13)
                for (var k = 1; k <= 4; k++)
                    if (this[x, y + k, z] != Keep && d > 9 || d <= 9 && z > 6) Set(x, y + k, z, Block.Air);
        }
        foreach (var (x, z) in ((int, int)[])[(-4, 12), (4, 12), (-12, 0), (12, 0), (0, -12)])
        {
            var y = GardenFloor + 1 - (int)Math.Ceiling(Math.Sqrt(x * x + z * z) - 11 + 0.5) / 2;
            y = Math.Min(y, GardenFloor + 1);
            Set(x, y, z, K(Ciel, "Socle de colonne"));
            Set(x, y + 1, z, K(Ciel, "Colonnette"));
            Set(x, y + 2, z, K(Ciel, "Lampadaire"));
        }

        // La cage d'escalier.
        for (var y = GardenFloor + 1; y <= CryptFloor - 1; y++)
        for (var z = -5; z <= 5; z++)
        for (var x = -5; x <= 5; x++)
            if (x * x + z * z <= 4.6 * 4.6) Set(x, y, z, x * x + z * z <= 2 ? K(Canyon, "Pierre ciselée") : Block.Air);
            // La cage est maçonnée : la roche ne se voit pas à l'intérieur.
            else if (x * x + z * z <= 6 * 6) Set(x, y, z, y % 4 == 0 ? K(Canyon, "Frise") : K(Brume, "Briques"));
        for (var z = -5; z <= 5; z++)
        for (var x = -5; x <= 5; x++)
            if (x * x + z * z <= 4.6 * 4.6) Set(x, GardenFloor, z, K(Canyon, x * x + z * z <= 5 ? "Mosaïque" : "Grandes dalles"));
        Spiral();
        // La porte du jardin, au sud, dans son avant-corps maçonné.
        for (var z = 5; z <= 9; z++)
        for (var x = -3; x <= 3; x++)
        for (var y = GardenFloor + 1; y <= GardenFloor + 6; y++)
            Set(x, y, z, Math.Abs(x) == 3 ? K(Ciel, "Grandes dalles") : y == GardenFloor + 6 ? K(Canyon, "Frise") : K(Ciel, "Petites briques"));
        for (var z = 3; z <= 12; z++)
        for (var x = -2; x <= 2; x++)
        {
            Set(x, GardenFloor, z, K(Canyon, "Grandes dalles"));
            var rise = Math.Abs(x) == 2 ? 3 : 4;
            for (var k = 1; k <= rise; k++) Set(x, GardenFloor + k, z, Block.Air);
        }
        foreach (var s in (int[])[-1, 1])
        {
            for (var k = 1; k <= 5; k++) Set(s * 3, GardenFloor + k, 9, K(Ciel, "Colonne cannelée"));
            Set(s * 3, GardenFloor + 6, 9, K(Ciel, "Chapiteau"));
            Set(s * 2, GardenFloor + 4, 9, K(Ciel, s < 0 ? "Arche (côté gauche)" : "Arche (côté droit)"));
            Set(s * 3, GardenFloor + 3, 10, K(Ciel, "Applique", North));
        }
        Box(-3, 3, GardenFloor + 7, GardenFloor + 7, 9, 9, K(Canyon, "Frise"));
    }

    /// <summary>L'escalier tournant : des demi-marches autour du noyau, du jardin à la salle des plumes.</summary>
    private void Spiral()
    {
        const int Rise = 2 * (CryptFloor - GardenFloor);
        // On part du sud et l'on finit après un tour et demi.
        const double Turns = (double)Rise / 14;
        for (var z = -5; z <= 5; z++)
        for (var x = -5; x <= 5; x++)
        {
            var d = x * x + z * z;
            if (d <= 2 || d > 4.6 * 4.6) continue;
            var a = (Turn(x, z) - 1 + 4) % 4 / 4;
            for (var turn = 0; turn <= (int)Turns + 1; turn++)
            {
                var step = (int)Math.Round((a + turn) * 14);
                if (step < 1 || step > Rise) continue;
                var half = 2 * (GardenFloor + 1) + step;
                var odd = (half & 1) != 0;
                var y = odd ? (half - 1) / 2 : half / 2 - 1;
                Set(x, y, z, K(Ciel, "Dalle (pierre polie)", odd ? 0 : 1));
                for (var k = 1; k <= 3; k++) Set(x, y + k, z, Block.Air);
            }
        }
        for (var y = GardenFloor + 3; y < CryptFloor; y += 4)
            Set(0, y, 2, K(Ciel, "Applique", North));
    }

    // ----- La salle de l'autel -----

    private static bool Chamfer(int x, int z, int half) =>
        Math.Abs(x) <= half && Math.Abs(z - HallZ) <= half && Math.Abs(x) + Math.Abs(z - HallZ) <= half * 2 - 4;

    private void Hall()
    {
        for (var z = HallZ - Half; z <= HallZ + Half; z++)
        for (var x = -Half; x <= Half; x++)
        {
            if (!Chamfer(x, z, Half)) continue;
            var inside = Chamfer(x, z, Half - 2);
            var a = Math.Abs(x);
            var floor = a <= 1 ? K(Canyon, "Carrelage") : (a + Math.Abs(z - HallZ)) % 5 == 0 ? K(Ciel, "Pierre ciselée") : K(Ciel, "Pierre polie");
            Set(x, 0, z, inside ? floor : K(Ciel, "Grandes dalles"));
            for (var y = 1; y < RoofY; y++)
            {
                if (inside) Set(x, y, z, Block.Air);
                else
                {
                    var pilaster = (a == Half && (z - HallZ + 40) % 5 == 0) || (Math.Abs(z - HallZ) == Half && (x + 40) % 5 == 0);
                    Set(x, y, z, y == 1 ? K(Brume, "Grandes dalles") : y == RoofY - 1 ? K(Canyon, "Frise")
                        : pilaster ? K(Ciel, "Pierre ciselée") : y == 5 ? K(Ciel, "Frise") : K(Ciel, "Petites briques"));
                }
            }
            // Le toit-terrasse, au pied de la déesse, à caissons vu d'en dessous.
            Set(x, RoofY, z, (x + 40) % 4 == 0 || (z + 40) % 4 == 0 ? K(Canyon, "Grandes dalles") : K(Ciel, "Grandes dalles"));
            for (var y = RoofY + 1; y <= RoofY + 4; y++) Set(x, y, z, Block.Air);
            if (!Chamfer(x, z, Half - 1)) Set(x, RoofY + 1, z, K(Ciel, "Balustrade"));
        }
        // La corniche extérieure et de hautes fenêtres à vitraux.
        for (var i = -8; i <= 8; i++)
        {
            Set(i, RoofY, HallZ + Half + 1, Stairs(Ciel, "pierre polie", North, true));
            Set(i, RoofY, HallZ - Half - 1, Stairs(Ciel, "pierre polie", South, true));
            Set(Half + 1, RoofY, HallZ + i, Stairs(Ciel, "pierre polie", West, true));
            Set(-Half - 1, RoofY, HallZ + i, Stairs(Ciel, "pierre polie", East, true));
        }
        foreach (var c in (int[])[-5, 5])
        for (var y = 2; y <= 8; y++)
        for (var w = -1; w <= 1; w++)
        {
            if (y == 8 && w != 0) continue;
            foreach (var s in (int[])[-1, 1])
            {
                Set(s * Half, y, HallZ + c + w, Block.Air);
                Set(s * (Half - 1), y, HallZ + c + w, K(Ciel, "Vitre en vitrail"));
            }
            Set(c * 6 / 5 + w, y, HallZ + Half, Block.Air);
            Set(c * 6 / 5 + w, y, HallZ + Half - 1, K(Ciel, "Vitre en vitrail"));
        }

        Gallery();
        AltarDais();
        // Lumières : un lustre et des appliques.
        foreach (var (x, z) in ((int, int)[])[(-3, -3), (3, -3), (-3, -9), (3, -9), (0, 0)])
        {
            Set(x, 9, z, K(Ciel, "Colonnette"));
            Set(x, 8, z, K(Canyon, "Lanterne suspendue"));
        }
        foreach (var z in (int[])[-12, -7, -2])
        foreach (var s in (int[])[-1, 1])
            Set(s * 9, 3, z, K(Canyon, "Applique", s > 0 ? East : West));
    }

    /// <summary>La galerie haute, l'escalier qui y monte (ouest) et celui qui va au toit (est).</summary>
    private void Gallery()
    {
        const int Floor = 5;
        for (var z = -15; z <= 3; z++)
        for (var x = -9; x <= 9; x++)
        {
            if (!Chamfer(x, z, Half - 2)) continue;
            var north = z <= -14 || z == -13 && Math.Abs(x) >= 5;
            var west = x <= -7 && z <= -8;
            var east = x >= 7 && z <= -12;
            if (!north && !west && !east) continue;
            Set(x, Floor, z, K(Canyon, "Parquet"));
            var edge = north && x is > -5 and < 5 && z == -14 || west && x == -7 && z > -12;
            if (edge) Set(x, Floor + 1, z, K(Ciel, "Balustrade"));
        }
        // Les colonnes qui la portent.
        foreach (var x in (int[])[-7, -3, 3, 7])
        {
            Set(x, 1, -14, K(Ciel, "Socle de colonne"));
            for (var y = 2; y <= 3; y++) Set(x, y, -14, K(Ciel, "Colonne cannelée"));
            Set(x, 4, -14, K(Ciel, "Chapiteau"));
        }
        // Ouest : dix demi-marches, du sud vers le nord.
        for (var i = 1; i <= 10; i++)
        foreach (var x in (int[])[-9, -8])
        {
            Deck(x, 2 - i, 2 + i, Vallees);
            if (i % 2 == 0) for (var y = 1; y <= i / 2 - 1; y++) Set(x, y, 2 - i, K(Ciel, "Petites briques"));
        }
        // Est : de la galerie au toit, du nord vers le sud.
        for (var i = 1; i <= 10; i++)
        foreach (var x in (int[])[8, 9])
        {
            var z = -12 + i;
            var half = 2 * (Floor + 1) + i;
            Deck(x, z, half, Vallees);
            // La trémie dans le toit.
            if (half + 4 > 2 * RoofY && (half - 1) / 2 < RoofY) Set(x, RoofY, z, Block.Air);
        }
        foreach (var x in (int[])[8, 9]) Set(x, RoofY, -1, K(Ciel, "Grandes dalles"));
        for (var z = -8; z <= -2; z++) Set(7, RoofY + 1, z, K(Ciel, "Balustrade"));
        // Sur la galerie nord : des coussins pour méditer au pied des ailes.
        foreach (var x in (int[])[-3, 3]) Set(x, 6, -15, K(Ciel, "Coussin"));
    }

    private void AltarDais()
    {
        // L'estrade : une marche de demi-bloc tout autour, puis l'autel.
        for (var x = -4; x <= 4; x++)
        for (var z = -13; z <= -9; z++)
        {
            var rim = Math.Abs(x) == 4 || z == -9;
            Set(x, 1, z, rim ? K(Canyon, "Dalle (pierre polie)") : Math.Abs(x) == 3 || z == -10 ? K(Canyon, "Frise") : K(Ciel, "Mosaïque"));
        }
        Set(Altar.X, Altar.Y, Altar.Z, Block.AutelSeil);
        foreach (var s in (int[])[-1, 1])
        {
            Set(s * 3, 2, -12, K(Canyon, "Brasero"));
            Set(s, 2, -13, K(Ciel, "Grappe de cristaux"));
            // Les deux grandes ailes sculptées derrière l'autel.
            foreach (var (x, y0, y1) in ((int, int, int)[])[(1, 3, 4), (2, 3, 7), (3, 4, 8), (4, 5, 9), (5, 6, 9), (6, 8, 9)])
                for (var y = y0; y <= y1; y++)
                    Set(s * x, y, -16, K(Canyon, (x + y) % 2 == 0 ? "Pierre polie" : "Frise"));
        }
        for (var y = 2; y <= 7; y++) Set(0, y, -16, y == 6 ? Block.AmbreBraise : K(Canyon, "Mosaïque"));
        Set(0, 3, -12, Block.Air);
        for (var z = -8; z <= 2; z++) Set(0, 1, z, K(Ciel, "Tapis"));
    }

    // ----- La salle des plumes -----

    private void Crypt()
    {
        const int Top = -2;
        for (var z = -16; z <= 4; z++)
        for (var x = -10; x <= 10; x++)
        {
            var inside = x is >= -9 and <= 9 && z is >= -15 and <= 3;
            for (var y = CryptFloor; y <= Top; y++)
                Set(x, y, z, y == CryptFloor ? K(Brume, (x + z + 40) % 4 == 0 ? "Mosaïque" : "Grandes dalles")
                    : inside && y < Top ? Block.Air
                    : y == Top ? K(Brume, "Briques") : (x + z + 40) % 4 == 0 ? K(Ciel, "Pierre gravée") : K(Brume, "Briques"));
        }
        // La trémie de l'escalier tournant, au milieu.
        for (var z = -5; z <= 5; z++)
        for (var x = -5; x <= 5; x++)
        {
            var d = x * x + z * z;
            if (d > 4.6 * 4.6) continue;
            if (z <= 3) Set(x, CryptFloor, z, d <= 2 ? K(Canyon, "Pierre ciselée") : Block.Air);
        }
        Spiral();
        // On sort de la trémie au sud-ouest, là où finit la dernière marche.
        for (var z = -6; z <= 5; z++)
        for (var x = -6; x <= 6; x++)
        {
            var d = x * x + z * z;
            if (d is > 21 and <= 31 && !(x <= 0 && z > 0) && z <= 3) Set(x, CryptFloor + 1, z, K(Ciel, "Balustrade"));
        }
        // L'escalier droit qui remonte vers la salle de l'autel.
        for (var i = 0; i <= 2 * -CryptFloor; i++)
        foreach (var x in (int[])[6, 7])
        {
            var z = -13 + i;
            if (z > 3) continue;
            var half = 2 - i;
            Deck(x, z, half, Vallees, "pierre polie");
            var y = (half & 1) != 0 ? (half - 1) / 2 : half / 2 - 1;
            if (y >= -1) Set(x, Top, z, K(Vallees, "Dalle (pierre polie)", (half & 1) != 0 ? 0 : 1));
            for (var under = y - 1; under > CryptFloor; under--) Set(x, under, z, K(Brume, "Petites briques"));
        }
        for (var z = -11; z <= -1; z++) Set(5, 1, z, K(Ciel, "Balustrade"));
        // Les piliers, les lampes et les offrandes aux plumes.
        foreach (var (x, z) in ((int, int)[])[(-6, -11), (-6, -4), (-6, 1), (2, -11), (-2, -11)])
        {
            Set(x, CryptFloor + 1, z, K(Ciel, "Socle de colonne"));
            for (var y = CryptFloor + 2; y <= Top - 2; y++) Set(x, y, z, K(Ciel, "Colonne cannelée"));
            Set(x, Top - 1, z, K(Ciel, "Chapiteau"));
        }
        foreach (var (x, z) in ((int, int)[])[(-4, -13), (4, -13), (-8, -6), (-8, 0), (2, -6), (-4, 2)])
            Set(x, Top - 1, z, K(Canyon, "Lanterne suspendue"));
        for (var x = -5; x <= 5; x += 2)
        {
            Set(x, CryptFloor + 1, -15, K(Ciel, "Stèle gravée", North));
            Set(x, CryptFloor + 3, -15, K(Ciel, "Applique", North));
        }
        Set(0, CryptFloor + 1, -13, K(Canyon, "Vasque"));
        foreach (var z in (int[])[-9, -7, -2, 0])
        {
            Set(-9, CryptFloor + 1, z, K(Vallees, "Bibliothèque", West));
            Set(-9, CryptFloor + 2, z, K(Vallees, "Bibliothèque", West));
        }
        Set(-9, CryptFloor + 1, -8, K(Ciel, "Coussin"));
        foreach (var z in (int[])[-8, -5]) Set(9, CryptFloor + 1, z, K(Canyon, "Urne"));
    }

    /// <summary>Les portes, percées en dernier : rien ne doit les boucher.</summary>
    private void Doorways()
    {
        foreach (var (z0, z1) in ((int, int)[])[(HallZ + Half - 1, HallZ + Half + 1)])
        for (var z = z0; z <= z1; z++)
        for (var x = -2; x <= 2; x++)
        {
            Set(x, 0, z, K(Canyon, "Grandes dalles"));
            for (var y = 1; y <= (Math.Abs(x) == 2 ? 5 : 6); y++) Set(x, y, z, Block.Air);
        }
        foreach (var s in (int[])[-1, 1])
        {
            for (var y = 1; y <= 6; y++) Set(s * 3, y, HallZ + Half + 1, K(Ciel, "Colonne cannelée"));
            Set(s * 3, 7, HallZ + Half + 1, K(Ciel, "Chapiteau"));
            Set(s * 2, 6, HallZ + Half, K(Ciel, s < 0 ? "Arche (côté gauche)" : "Arche (côté droit)"));
            Set(s * 4, 5, HallZ + Half + 1, K(Ciel, "Bannière", North));
            Set(s * 4, 4, HallZ + Half + 1, K(Ciel, "Bannière", North));
        }
        Box(-3, 3, 8, 8, HallZ + Half, HallZ + Half, K(Canyon, "Frise"));
        Set(0, 7, HallZ + Half, K(Canyon, "Mosaïque"));
    }

    // ----- Les pavillons de la couronne -----

    private void Pavilions()
    {
        Gate();
        // Atelier des voiles, à l'est.
        var (x, y, z) = Pavilion(1, West);
        Set(x - 1, y + 1, z - 1, K(Canyon, "Table"));
        Set(x, y + 1, z - 1, K(Canyon, "Table"));
        Set(x - 1, y + 2, z - 1, K(Ciel, "Tapis"));
        Set(x, y + 1, z, K(Ciel, "Tabouret"));
        for (var k = -2; k <= 2; k++) Set(x + k, y + 1, z - 4, K(Ciel, k % 2 == 0 ? "Étoffe brodée" : "Étoffe"));
        for (var k = -1; k <= 1; k++) Set(x + k, y + 2, z - 4, K(Canyon, "Étoffe"));
        Set(x + 3, y + 1, z + 2, K(Pres, "Tonneau"));
        Set(x + 3, y + 1, z + 1, K(Pres, "Caisse"));
        Set(x - 2, y + 1, z + 3, K(Vallees, "Treillis"));

        // Bibliothèque des vents, à l'ouest.
        (x, y, z) = Pavilion(5, East);
        for (var k = -3; k <= 3; k++)
        for (var h = 1; h <= 3; h++)
            Set(x + k, y + h, z - 4 + (Math.Abs(k) == 3 ? 1 : 0), K(Vallees, "Bibliothèque", North));
        Set(x, y + 1, z, K(Canyon, "Table"));
        Set(x, y + 2, z, K(Ciel, "Bougies"));
        Set(x - 1, y + 1, z, K(Canyon, "Chaise", West));
        Set(x + 1, y + 1, z + 1, K(Ciel, "Coussin"));
        Set(x - 4, y + 1, z + 1, K(Vallees, "Bibliothèque", West));
        Set(x - 4, y + 2, z + 1, K(Vallees, "Bibliothèque", West));

        // Le dortoir des pèlerins, au nord-est.
        (x, y, z) = Pavilion(2, West);
        foreach (var k in (int[])[-3, -1, 1])
        {
            Set(x + k, y + 1, z - 3, Block.Lit);
            Set(x + k, y + 1, z - 2, K(Canyon, "Tapis"));
        }
        Set(x - 2, y + 1, z + 3, Block.Etabli);
        Set(x + 2, y + 1, z + 2, K(Canyon, "Table"));
        Set(x + 2, y + 1, z + 3, K(Canyon, "Banc", South));
        Set(x - 3, y + 1, z + 2, K(Pres, "Tonneau"));

        Garden();
        Belvedere();
    }

    /// <summary>Un pavillon rond à colonnes et toit de tuiles ; renvoie son centre au niveau du sol.</summary>
    private (int X, int Y, int Z) Pavilion(int island, int door)
    {
        var (cx, y, cz, _) = Crown[island];
        const int R = 5;
        for (var z = -R - 1; z <= R + 1; z++)
        for (var x = -R - 1; x <= R + 1; x++)
        {
            var d = x * x + z * z;
            if (d > (R + 1) * (R + 1) + 2) continue;
            var wall = d > R * R - R - 2 && d <= R * R + R;
            Set(cx + x, y, cz + z, d > R * R + R ? K(Canyon, "Frise") : wall ? K(Ciel, "Grandes dalles")
                : d <= 5 ? K(Canyon, "Mosaïque") : K(Canyon, "Parquet"));
            for (var k = 1; k <= 8; k++) Set(cx + x, y + k, cz + z, Block.Air);
            if (!wall) continue;
            var column = x == 0 || z == 0 || Math.Abs(Math.Abs(x) - Math.Abs(z)) == 0;
            for (var k = 1; k <= 4; k++)
                Set(cx + x, y + k, cz + z, column ? K(Ciel, k == 1 ? "Socle de colonne" : k == 4 ? "Chapiteau" : "Colonne cannelée")
                    : k == 1 ? K(Ciel, "Petites briques") : k == 4 ? K(Ciel, "Frise") : K(Ciel, "Vitre en vitrail"));
        }
        // Le toit : une corolle de tuiles bleues et sa flèche.
        ReadOnlySpan<double> roof = [6.6, 5.6, 4.4, 3.2, 1.8];
        for (var k = 0; k < roof.Length; k++)
        {
            var r = roof[k];
            var above = k + 1 < roof.Length ? roof[k + 1] : 0;
            for (var z = -7; z <= 7; z++)
            for (var x = -7; x <= 7; x++)
            {
                var d = Math.Sqrt(x * x + z * z);
                if (d > r || k > 0 && d < above - 1.2) continue;
                if (k == 0 && d < 5.2) { Set(cx + x, y + 5, cz + z, (x + 40) % 3 == 0 ? K(Vallees, "Planches") : K(Ciel, "Planches")); continue; }
                Set(cx + x, y + 5 + k, cz + z, k == 0 ? K(Brume, "Dalle (tuiles)") : K(Brume, x == 0 || z == 0 ? "Pierre polie" : "Tuiles"));
            }
        }
        Set(cx, y + 10, cz, K(Canyon, "Pilier"));
        Set(cx, y + 11, cz, K(Canyon, "Colonnette"));
        Set(cx, y + 12, cz, K(Canyon, "Grappe de cristaux"));
        Set(cx, y + 4, cz, K(Canyon, "Lanterne suspendue"));
        // La porte, du côté des ponts.
        var (dx, dz) = door switch { North => (0, -1), East => (1, 0), South => (0, 1), _ => (-1, 0) };
        for (var s = -1; s <= 1; s++)
        for (var out_ = R - 1; out_ <= R + 1; out_++)
        for (var k = 1; k <= 3; k++)
            Set(cx + dx * out_ + dz * s, y + k, cz + dz * out_ + dx * s, Block.Air);
        // Les deux autres passages, vers les îles voisines.
        foreach (var side in (int[])[-1, 1])
        for (var s = -1; s <= 0; s++)
        for (var out_ = R - 1; out_ <= R + 1; out_++)
        for (var k = 1; k <= 3; k++)
            Set(cx + dz * out_ * side + dx * s, y + k, cz + dx * out_ * side + dz * s, Block.Air);
        return (cx, y, cz);
    }

    /// <summary>Le quai des brises : la porte du vent qui accueille le voyageur.</summary>
    private void Gate()
    {
        var (cx, y, cz, _) = Crown[0];
        for (var z = -8; z <= 8; z++)
        for (var x = -8; x <= 8; x++)
        {
            var d = x * x + z * z;
            if (d > 68) continue;
            Set(cx + x, y, cz + z, d > 52 ? K(Canyon, "Frise") : Math.Abs(x) <= 1 ? K(Canyon, "Carrelage")
                : d is > 12 and < 22 ? K(Mer, "Mosaïque") : K(Ciel, "Grandes dalles"));
            for (var k = 1; k <= 4; k++) Set(cx + x, y + k, cz + z, Block.Air);
        }
        foreach (var s in (int[])[-1, 1])
        {
            for (var k = 1; k <= 9; k++) Set(cx + s * 5, y + k, cz + 5, K(Ciel, k == 1 ? "Socle de colonne" : k == 9 ? "Chapiteau" : "Colonne cannelée"));
            Set(cx + s * 4, y + 9, cz + 5, K(Ciel, s < 0 ? "Arche (côté gauche)" : "Arche (côté droit)"));
            Set(cx + s * 5, y + 7, cz + 4, K(Canyon, "Applique", South));
            Set(cx + s * 4, y + 1, cz - 5, K(Ciel, "Stèle gravée"));
            Set(cx + s * 7, y + 1, cz, K(Ciel, "Socle de colonne"));
            Set(cx + s * 7, y + 2, cz, K(Canyon, "Brasero"));
        }
        for (var x = -7; x <= 7; x++)
        {
            Set(cx + x, y + 10, cz + 5, K(Canyon, "Frise"));
            Set(cx + x, y + 11, cz + 5, K(Brume, Math.Abs(x) == 7 ? "Tuiles" : "Dalle (tuiles)"));
            if (Math.Abs(x) == 7) Set(cx + x, y + 12, cz + 5, K(Brume, "Dalle (tuiles)"));
        }
        Set(cx, y + 12, cz + 5, K(Canyon, "Grappe de cristaux"));
        Set(cx, y + 9, cz + 5, K(Canyon, "Lanterne suspendue"));
    }

    /// <summary>Le jardin des brises : une pergola, un bassin et des fleurs.</summary>
    private void Garden()
    {
        var (cx, y, cz, _) = Crown[4];
        for (var z = -8; z <= 8; z++)
        for (var x = -8; x <= 8; x++)
        {
            var d = x * x + z * z;
            if (d > 68) continue;
            var path = Math.Abs(x) <= 1 || Math.Abs(z) <= 1;
            if (path) Set(cx + x, y, cz + z, K(Ciel, "Grandes dalles"));
            for (var k = 1; k <= 7; k++) Set(cx + x, y + k, cz + z, Block.Air);
            if (path || d > 60) continue;
            var r = Noise.Hash(Seed + 40, x, 0, z) % 100;
            if (r < 24) Set(cx + x, y + 1, cz + z, K(Ciel, "Parterre"));
            else if (r < 36) Set(cx + x, y + 1, cz + z, K(Pres, "Haute fleur"));
            else if (r < 50) Set(cx + x, y + 1, cz + z, Block.FleurAzur);
        }
        foreach (var (x, z) in ((int, int)[])[(-4, -4), (4, -4), (-4, 4), (4, 4)])
        {
            for (var k = 1; k <= 4; k++) Set(cx + x, y + k, cz + z, K(Vallees, "Poteau"));
        }
        for (var i = -4; i <= 4; i++)
        foreach (var s in (int[])[-4, 4])
        {
            Set(cx + i, y + 5, cz + s, K(Vallees, "Poutre", 0));
            Set(cx + s, y + 5, cz + i, K(Vallees, "Poutre", 1));
            if ((i & 1) == 0) Set(cx + i, y + 4, cz + s, K(Pres, "Liane"));
        }
        Set(cx, y + 1, cz, K(Ciel, "Vasque"));
        Set(cx - 3, y + 1, cz - 2, K(Ciel, "Banc", West));
        Set(cx + 3, y + 1, cz + 2, K(Ciel, "Banc", East));
        Tree(cx - 5, y, cz - 5, 5, Block.FeuillageRose);
        Tree(cx - 6, y, cz + 4, 3, Block.FeuillageRose);
    }

    /// <summary>La tour du guetteur, au nord : une échelle, un étage, et la vue sur la couronne.</summary>
    private void Belvedere()
    {
        var (cx, y, cz, _) = Crown[3];
        const int R = 4, Floor = 7;
        for (var z = -R - 1; z <= R + 1; z++)
        for (var x = -R - 1; x <= R + 1; x++)
        {
            var d = x * x + z * z;
            if (d > R * R + R + 6) continue;
            var wall = d > R * R - R && d <= R * R + R;
            for (var k = 1; k <= 13; k++) Set(cx + x, y + k, cz + z, Block.Air);
            if (d > R * R + R) continue;
            Set(cx + x, y, cz + z, K(Ciel, wall ? "Grandes dalles" : "Carrelage"));
            Set(cx + x, y + Floor, cz + z, K(Vallees, "Planches"));
            if (wall)
                for (var k = 1; k < Floor; k++)
                    Set(cx + x, y + k, cz + z, k == 1 ? K(Ciel, "Grandes dalles") : k == Floor - 1 ? K(Canyon, "Frise")
                        : (x == 0 || z == 0) && k is 3 or 4 ? K(Ciel, "Vitre en vitrail") : K(Ciel, "Petites briques"));
            if (wall) Set(cx + x, y + Floor + 1, cz + z, K(Ciel, "Balustrade"));
        }
        foreach (var (x, z) in ((int, int)[])[(-3, -3), (3, -3), (-3, 3), (3, 3)])
        for (var k = Floor + 1; k <= Floor + 4; k++)
            Set(cx + x, y + k, cz + z, K(Ciel, "Colonnette"));
        for (var k = 0; k <= 4; k++)
        for (var z = -4 + k; z <= 4 - k; z++)
        for (var x = -4 + k; x <= 4 - k; x++)
            Set(cx + x, y + Floor + 5 + k, cz + z, K(Brume, k == 4 ? "Pierre polie" : Math.Max(Math.Abs(x), Math.Abs(z)) == 4 - k ? "Dalle (tuiles)" : "Tuiles"));
        Set(cx, y + Floor + 10, cz, K(Canyon, "Grappe de cristaux"));
        Set(cx, y + Floor + 4, cz, K(Canyon, "Lanterne suspendue"));
        Set(cx, y + Floor - 1, cz, K(Canyon, "Lanterne suspendue"));
        // Portes à l'est, à l'ouest et au sud.
        for (var k = 1; k <= 3; k++)
        {
            for (var s = -1; s <= 1; s++) Set(cx + s, y + k, cz + R, Block.Air);
            foreach (var x in (int[])[-R, R]) for (var z = -1; z <= 1; z++) Set(cx + x, y + k, cz + z, Block.Air);
        }
        // L'échelle contre le mur nord.
        for (var k = 1; k <= Floor + 1; k++) Set(cx + 1, y + k, cz - 3, K(Vallees, "Échelle", North));
        for (var k = 1; k <= Floor; k++) Set(cx + 1, y + k, cz - 4, K(Ciel, "Petites briques"));
        Set(cx - 2, y + 1, cz - 2, K(Pres, "Caisse"));
        Set(cx - 3, y + 1, cz, Block.Air);
        Set(cx - 2, y + Floor + 1, cz + 1, K(Canyon, "Table"));
    }

    // ----- L'échelle du vent -----

    /// <summary>
    /// La liane géante du sol jusqu'au quai, son câble, ses paliers tous les vingt blocs
    /// et l'ancre de pierre à son pied. Elle dépend du terrain : on la pose colonne par colonne.
    /// </summary>
    public static void Ascent(Chunk chunk, int x, int z, int lx, int lz, int terrain, int ground)
    {
        var dz = lz - LadderZ;
        var d2 = lx * lx + dz * dz;
        if (Math.Abs(lx) > 6 || Math.Abs(dz) > 6) return;
        var top = ground + QuayY;
        var liana = dz == 0 && lx is 0 or 1;

        // L'ancre : un socle rond, des bornes et la stèle du départ.
        if (d2 <= 30 && terrain < ground - 40)
        {
            chunk.Set(x, terrain, z, d2 > 20 ? K(Canyon, "Frise") : d2 < 5 ? K(Canyon, "Mosaïque") : K(Ciel, "Grandes dalles"));
            for (var y = terrain + 1; y <= terrain + 7; y++) chunk.Set(x, y, z, Block.Air);
            if (Math.Abs(lx) == 4 && Math.Abs(dz) == 2)
            {
                chunk.Set(x, terrain + 1, z, K(Ciel, "Socle de colonne"));
                chunk.Set(x, terrain + 2, z, K(Canyon, "Brasero"));
            }
            if (lx == -2 && dz == 0) chunk.Set(x, terrain + 1, z, K(Ciel, "Stèle gravée", East));
        }

        // La liane géante : une tige de bois vivant qui ondule, des feuilles et des brins qui pendent autour.
        if (liana)
            for (var y = terrain + 1; y <= top + 1; y++) chunk.Set(x, y, z, Block.Liane);
        if (dz is >= 1 and <= 3 && lx is >= -2 and <= 3)
            for (var y = terrain + 1; y <= top + 3; y++)
            {
                // La tige : toujours contre la liane, renflée tantôt d'un côté, tantôt de l'autre.
                var sway = (y / 7 % 4) switch { 1 => 1, 3 => -1, _ => 0 };
                var stem = dz == 1 && lx is 0 or 1 || dz == 2 && lx - sway is 0 or 1 && y % 7 is > 1 and < 6;
                if (stem) chunk.Set(x, y, z, Block.TroncVoute);
                else if (Noise.Value3(Seed + 51, lx, y, dz, 3) > 44000 && dz <= 2) chunk.Set(x, y, z, Block.FeuillageVoute);
                else if (Noise.Hash(Seed + 52, lx, y / 6, dz) % 5 == 0) chunk.Set(x, y, z, Block.Liane);
            }
        if (dz == 1 && lx == 0) chunk.Set(x, top + 4, z, K(Canyon, "Brasero"));

        // Les paliers : une petite terrasse de bois sur un rocher flottant, au nord de la liane.
        var pz = lz - (LadderZ - 2);
        var p2 = (lx * lx) + (pz * pz);
        if (p2 > 10 || dz >= 0) return;
        for (var floor = top - 22; floor > terrain + 8; floor -= 22)
        {
            chunk.Set(x, floor, z, p2 > 6 ? K(Vallees, "Planches") : K(Ciel, "Planches"));
            for (var y = floor + 1; y <= floor + 3; y++) chunk.Set(x, y, z, Block.Air);
            for (var k = 1; k <= 4; k++)
                if (p2 <= 10 - k * 3 + (int)(Noise.Hash(Seed + 50, lx, k, lz) % 3))
                    chunk.Set(x, floor - k, z, Stone(lx, floor - k, lz));
            if (p2 is > 6 and <= 10 && pz < 0)
            {
                chunk.Set(x, floor + 1, z, K(Vallees, "Clôture"));
                if (lx == 0) chunk.Set(x, floor + 2, z, K(Ciel, "Lanterne suspendue"));
            }
        }
    }
}
