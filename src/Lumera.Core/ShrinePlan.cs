namespace Lumera.Core;

/// <summary>Un pavé de blocs, bornes comprises, relatif au sanctuaire (y = 0 : son dallage).</summary>
public readonly record struct ShrineBox(int MinX, int MaxX, int MinY, int MaxY, int MinZ, int MaxZ)
{
    public bool Covers(int x, int z, int margin = 0) =>
        x >= MinX - margin && x <= MaxX + margin && z >= MinZ - margin && z <= MaxZ + margin;

    public bool Contains(int x, int y, int z) => y >= MinY && y <= MaxY && Covers(x, z);
}

/// <summary>Une toile de blocs pour dessiner un monument : tout ce qui n'est pas peint reste tel quel.</summary>
public sealed class ShrineCanvas
{
    private readonly ushort[] _cells;

    public ShrineCanvas(ShrineBox box)
    {
        Box = box;
        _cells = new ushort[(box.MaxX - box.MinX + 1) * (box.MaxY - box.MinY + 1) * (box.MaxZ - box.MinZ + 1)];
        Array.Fill(_cells, TerrainGenerator.ShrinePlan.Keep);
    }

    public ShrineBox Box { get; }

    private int Index(int x, int y, int z) =>
        ((y - Box.MinY) * (Box.MaxZ - Box.MinZ + 1) + z - Box.MinZ) * (Box.MaxX - Box.MinX + 1) + x - Box.MinX;

    public ushort this[int x, int y, int z] => Box.Contains(x, y, z) ? _cells[Index(x, y, z)] : TerrainGenerator.ShrinePlan.Keep;

    public void Set(int x, int y, int z, Block b)
    {
        if (Box.Contains(x, y, z)) _cells[Index(x, y, z)] = (ushort)b;
    }

    public void Fill(int x0, int x1, int y0, int y1, int z0, int z1, Block b)
    {
        for (var y = y0; y <= y1; y++)
        for (var z = z0; z <= z1; z++)
        for (var x = x0; x <= x1; x++)
            Set(x, y, z, b);
    }

    /// <summary>Un disque plein de la hauteur <paramref name="y0"/> à <paramref name="y1"/>.</summary>
    public void Disc(int cx, int cz, int radius, int y0, int y1, Block b)
    {
        for (var z = -radius; z <= radius; z++)
        for (var x = -radius; x <= radius; x++)
            if (x * x + z * z <= radius * radius + radius)
                Fill(cx + x, cx + x, y0, y1, cz + z, cz + z, b);
    }
}

public sealed partial class TerrainGenerator
{
    /// <summary>
    /// Ce qu'un monument doit dire au monde. Les coordonnées sont relatives au sanctuaire :
    /// x vers l'est, z vers le sud (la façade), y = 0 au niveau du dallage (<see cref="Shrine.Ground"/>).
    /// Le même dessin sur toutes les machines : ni hasard libre, ni horloge. Un plan n'a pas d'état
    /// (le monde est passé en paramètre) ; étant imbriqué dans le générateur, il voit tout son terrain.
    /// </summary>
    internal abstract class ShrinePlan
    {
        /// <summary>« Ne rien toucher ».</summary>
        public const ushort Keep = ushort.MaxValue;

        public abstract God God { get; }

        // ----- Encombrement -----

        /// <summary>Hors de ce pavé, le monument n'écrit aucun bloc. Au plus ±220 en x et z.</summary>
        public abstract ShrineBox Footprint { get; }

        /// <summary>L'intérieur (ou le cœur) du lieu : pour l'ombre, les vues et les tests.</summary>
        public abstract ShrineBox Interior { get; }

        /// <summary>La case de l'autel : le bloc qui s'y trouve doit être celui de la divinité.</summary>
        public abstract (int X, int Y, int Z) Altar { get; }

        /// <summary>D'où part la colonne de lumière.</summary>
        public abstract (int X, int Y, int Z) Beacon { get; }

        // ----- Emplacement -----

        /// <summary>
        /// Le lieu proposé autour de (x, z) : le centre, la hauteur du dallage et son intérêt (le plus haut
        /// gagne), ou null si le biome ou le relief ne convient pas. Ne pas y appeler <c>Built</c>,
        /// <c>NearShrine</c> ni rien qui dépende des sanctuaires.
        /// </summary>
        public abstract (int X, int Ground, int Z, double Score)? Site(TerrainGenerator g, int x, int z);

        /// <summary>Les villages, les lieux rares et les autres sanctuaires sont-ils assez loin ?</summary>
        public virtual bool Accepts(TerrainGenerator g, int x, int ground, int z) => g.ShrineAlone(x, z);

        /// <summary>Au-delà de cet intérêt, la recherche s'arrête.</summary>
        public virtual double GoodEnough => double.MaxValue;

        // ----- Blocs -----

        /// <summary>Le bloc à cet endroit du pavé, ou <see cref="Keep"/>.</summary>
        public abstract ushort Cell(int x, int y, int z);

        /// <summary>Ce qui remplit sous le dallage jusqu'au terrain (y négatif), ou null : rien.</summary>
        public virtual Block? Foundation(int x, int y, int z) => null;

        /// <summary>Les coffres, avec leur contenu.</summary>
        public virtual IEnumerable<(int X, int Y, int Z, (int Item, int Count)[] Loot)> Chests => [];

        /// <summary>Après les blocs d'une colonne (puits de lumière, etc.). <paramref name="terrain"/> : la hauteur du sol d'avant.</summary>
        public virtual void Column(Chunk chunk, int x, int z, int lx, int lz, int terrain, int ground) { }

        /// <summary>
        /// La hauteur sous laquelle il fait sombre : <paramref name="terrain"/> à ciel ouvert, la voûte
        /// dans une salle close. Sert à la génération comme au chargement d'un chunk.
        /// </summary>
        public virtual int Shade(int x, int z, int terrain, int ground) => terrain;

        // ----- Le paysage autour (facultatif) -----

        /// <summary>Vrai si le plan remodèle le terrain : <see cref="Land"/> et <see cref="Dress"/> sont alors appelés.</summary>
        public virtual bool ShapesLand => false;

        /// <summary>La zone remodelée (au plus ±220 en x et z).</summary>
        public virtual ShrineBox Zone => Footprint;

        /// <summary>La nouvelle hauteur du sol, à partir de la hauteur naturelle.</summary>
        public virtual int Land(TerrainGenerator g, Shrine s, int x, int z, int natural) => natural;

        /// <summary>Habille le terrain remodelé, avant les arbres et la végétation.</summary>
        public virtual void Dress(TerrainGenerator g, Shrine s, Chunk chunk, int ox, int oz, int[] ground) { }

        /// <summary>Aucun arbre ni décor dans cette colonne.</summary>
        public virtual bool KeepsClear(int x, int z) => Footprint.Covers(x, z, 8);

        /// <summary>Une trouée qui laisse voir le monument de loin.</summary>
        public virtual bool View(int x, int z, int extra) => false;

        /// <summary>Faux pour un monument en l'air : le sol en dessous ne change pas.</summary>
        public virtual bool OnLand => true;

        /// <summary>Sur une montagne du monument : 0 ailleurs, 1 en pente douce (la forêt y monte), 2 en paroi.</summary>
        public virtual int Slope(TerrainGenerator g, Shrine s, int x, int z, int ground) => 0;
    }

    private static readonly ShrinePlan[] Plans = [new DorrunSite(), new YshaelPlan(), new OumePlan(), new SeilPlan()];

    private static ShrinePlan PlanOf(God god) => Plans[(int)god];

    /// <summary>La case de l'autel d'une divinité, relative à son sanctuaire.</summary>
    public static (int X, int Y, int Z) ShrineAltar(God god) => PlanOf(god).Altar;

    public static (int X, int Y, int Z) ShrineBeacon(God god) => PlanOf(god).Beacon;

    public static ShrineBox ShrineFootprint(God god) => PlanOf(god).Footprint;

    public static ShrineBox ShrineInterior(God god) => PlanOf(god).Interior;
}
