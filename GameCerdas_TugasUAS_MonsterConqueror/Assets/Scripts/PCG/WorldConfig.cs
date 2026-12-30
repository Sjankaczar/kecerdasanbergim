using UnityEngine;

namespace MonsterConqueror.PCG
{
    [CreateAssetMenu(fileName = "WorldConfig", menuName = "PCG/World Config")]
    public class WorldConfig : ScriptableObject
    {
        [Header("Map Dimensions")]
        [Tooltip("Lebar peta dalam unit grid (X)")]
        [Range(40, 300)] public int mapWidth = 120;

        [Tooltip("Panjang peta dalam unit grid (Z)")]
        [Range(40, 300)] public int mapHeight = 120;

        [Tooltip("Skala ukuran tiap unit grid dalam meter")]
        [Min(0.5f)] public float tileSize = 1.5f;

        [Header("Randomization")]
        public int seed = 12345;
        public bool randomSeed = false;

        [Header("Surface Resolution (Anti-Square)")]
        [Tooltip("Resolusi tekstur prosedural permukaan (512, 1024, atau 2048). Menghilangkan 100% pola tangga/kotak-kotak pada sumbu X & Z")]
        public int textureResolution = 1024;

        [Tooltip("Kekuatan pengacakan titik vertex pada sumbu X & Z untuk kontur mesh alami")]
        [Range(0f, 0.45f)] public float vertexJitterStrength = 0.25f;

        [Header("Surface Colors")]
        [Tooltip("Warna tanah Area 1")]
        public Color area1Color = new Color(0.95f, 0.20f, 0.20f); // Merah

        [Tooltip("Warna tanah Area 2")]
        public Color area2Color = new Color(0.95f, 0.88f, 0.15f); // Kuning

        [Tooltip("Warna tanah Area 3")]
        public Color area3Color = new Color(0.95f, 0.20f, 0.85f); // Magenta / Ungu

        [Tooltip("Warna tanah Hutan (seragam di ketiga area)")]
        public Color forestColor = new Color(0.18f, 0.90f, 0.25f); // Hijau

        [Tooltip("Warna jalan setapak (seragam di ketiga area)")]
        public Color pathColor = new Color(0.58f, 0.38f, 0.18f); // Coklat

        [Header("Terrain Height (Perlin Noise)")]
        [Tooltip("Skala frekuensi noise medan. Semakin kecil semakin landai dan lebar bukitnya.")]
        [Range(0.01f, 0.2f)] public float noiseScale = 0.035f;

        [Tooltip("Tingkat layer detail noise.")]
        [Range(1, 6)] public int noiseOctaves = 4;

        [Tooltip("Ketinggian maksimum medan bukit/lembah.")]
        [Range(1f, 25f)] public float heightMultiplier = 6f;

        [Tooltip("Pengaruh layer frekuensi tinggi terhadap ketinggian (biasanya 0.5)")]
        [Range(0.1f, 1f)] public float persistence = 0.5f;

        [Tooltip("Pengali frekuensi untuk tiap octave (biasanya 2.0)")]
        [Range(1.5f, 3.5f)] public float lacunarity = 2.0f;

        [Header("Area & Borders (Domain Warping)")]
        [Tooltip("Kekuatan gelombang distorsi perbatasan wilayah (semakin tinggi, semakin acak berliku batasnya)")]
        [Range(0f, 30f)] public float borderWarpStrength = 14f;

        [Tooltip("Frekuensi noise distorsi perbatasan")]
        [Range(0.01f, 0.15f)] public float borderWarpScale = 0.04f;

        [Header("Villages")]
        [Tooltip("Jumlah bangunan kubus per desa")]
        [Range(3, 15)] public int buildingsPerVillage = 6;

        [Tooltip("Radius area desa dari pusat desa")]
        [Range(4f, 20f)] public float villageRadius = 9f;

        [Tooltip("Jarak minimum antarbangunan di desa")]
        [Range(1.5f, 8f)] public float buildingMinDistance = 3.5f;

        [Tooltip("Radius perataan tanah di sekitar desa agar tanahnya landai")]
        [Range(4f, 25f)] public float villageFlattenRadius = 12f;

        [Header("Forests & Morphological Closing")]
        [Tooltip("Jumlah gugusan hutan per area")]
        [Range(1, 8)] public int forestClustersPerArea = 4;

        [Tooltip("Radius masing-masing gugusan hutan")]
        [Range(3f, 15f)] public float forestClusterRadius = 8f;

        [Tooltip("Kerapatan awal sebaran tanah hutan dalam gugusan sebelum closing")]
        [Range(0.3f, 1f)] public float forestDensity = 0.65f;

        [Tooltip("Radius elemen penutup pada Morphological Closing untuk menutup lubang di dalam hutan")]
        [Range(1, 3)] public int morphologicalClosingRadius = 1;

        [Tooltip("Jumlah iterasi Morphological Closing")]
        [Range(1, 4)] public int morphologicalClosingIterations = 2;

        [Header("Outposts")]
        [Tooltip("Berapa tile area yang mewakili 1 posko (misal tiap 700 tile = +1 posko)")]
        [Range(200, 2000)] public int tilesPerOutpost = 750;

        [Tooltip("Jumlah posko minimal per area")]
        [Range(1, 5)] public int minOutpostsPerArea = 1;

        [Tooltip("Jumlah posko maksimal per area")]
        [Range(1, 10)] public int maxOutpostsPerArea = 4;

        [Tooltip("Jarak minimum posko ke pusat desa")]
        [Range(10f, 60f)] public float outpostMinDistFromVillage = 22f;

        [Tooltip("Radius pagar pelindung di sekeliling posko")]
        [Range(2f, 6f)] public float outpostFenceRadius = 3f;

        [Header("Paths & Roads")]
        [Tooltip("Lebar jalan setapak dalam hitungan grid (dihitung kontinu tanpa pixel kotak-kotak)")]
        [Range(0.5f, 5f)] public float pathWidth = 2.2f;

        [Tooltip("Penalti mendaki lereng curam dalam pencarian jalur A*")]
        [Range(1f, 10f)] public float pathSlopePenalty = 4f;

        [Tooltip("Penalti memotong hutan saat mencari jalur A*")]
        [Range(1f, 5f)] public float pathForestPenalty = 1.8f;

        [Tooltip("Radius perataan ketinggian di sepanjang jalan")]
        [Range(0.5f, 3f)] public float pathFlattenRadius = 1.5f;

        [Header("World Boundary")]
        [Tooltip("Apakah memunculkan pagar keliling di tepi batas dunia")]
        public bool spawnBoundaryFence = true;

        [Header("Area Barriers (Hologram)")]
        [Tooltip("Tampilkan dinding hologram transparan di sepanjang perbatasan antar 3 area")]
        public bool spawnAreaBarriers = true;

        [Tooltip("Tinggi dinding hologram di atas permukaan tanah (satuan dunia)")]
        [Range(1f, 30f)] public float areaBarrierHeight = 7f;

        [Tooltip("Kedalaman dinding ditanam ke dalam tanah agar tidak ada celah di kontur miring")]
        [Range(0f, 3f)] public float areaBarrierEmbedDepth = 0.8f;

        [Tooltip("Warna hologram barrier")]
        public Color areaBarrierColor = new Color(0.30f, 0.92f, 1f, 1f);

        [Tooltip("Blokir pergerakan pemain di dinding hologram. Aktif secara default agar area yang masih terkunci benar-benar tidak bisa dilewati.")]
        public bool areaBarrierBlocksMovement = true;
    }
}
