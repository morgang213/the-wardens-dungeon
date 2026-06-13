using System;
using TopDownRPG.Combat;
using TopDownRPG.Core;
using TopDownRPG.Dungeon;
using TopDownRPG.Enemies;
using TopDownRPG.Items;
using TopDownRPG.Player;
using TopDownRPG.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using File = System.IO.File;
using Directory = System.IO.Directory;
using Path = System.IO.Path;
using Object = UnityEngine.Object;

namespace TopDownRPG.EditorTools
{
    /// Builds the entire dungeon from code: placeholder sprites, tiles, prefabs,
    /// the six-room layout, doors, lighting, and UI. Idempotent — safe to re-run.
    ///
    /// Layout (room grid):   [Archers' Gallery][Warden's Lair][War Room   ]
    ///                       [Guard Hall      ][Great Hall   ][Charger Pen]
    /// Clear the four chambers to spawn the boss key in the Great Hall.
    ///
    /// NOTE: data assets are loaded-or-created in place (stable GUIDs) and prefab
    /// fields are wired to the loaded persistent instances. Never hold a reference
    /// from CreateInstance across an overwrite — that's how prefab refs go null.
    public static class SceneBootstrap
    {
        private const string Root = "Assets/_Project";
        private const string SpritesFolder = Root + "/Sprites";
        private const string TilesFolder = Root + "/Tiles";
        private const string PrefabsFolder = Root + "/Prefabs";
        private const string ScenesFolder = Root + "/Scenes";
        private const string DataFolder = Root + "/Data";
        private const string AnimationsFolder = Root + "/Animations";
        private const string AudioFolder = Root + "/Audio";
        private const string ArtFolder = Root + "/Art"; // user-provided images; never written by the generator
        private const int PixelsPerUnit = 32;
        private const int RoomW = 24;
        private const int RoomH = 14;

        private static readonly Color32 Transparent = new Color32(0, 0, 0, 0);
        private static readonly Color WarmTorch = new Color(1f, 0.72f, 0.38f);
        private static readonly Color RedTorch = new Color(1f, 0.28f, 0.18f);

        [MenuItem("Tools/TopDownRPG/Build Dungeon Scene")]
        public static void BuildDungeonScene()
        {
            // Create the scene FIRST. NewScene(Single) sweeps unused assets in batch
            // mode — any custom ScriptableObject loaded before this point and held only
            // by a C# local gets unloaded, and references to it serialize as null.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            EnsureFolders();

            // --- Character sprites (directional frame sets: down/up/side × idle/walk/walk) ---
            var heroFrames = MakeCharacterFrames("Hero", 32, new CharacterSpec
            {
                // dark knight crusader: steel great-helm, gunmetal plate, red cape & cross
                Skin = new Color32(96, 102, 118, 255),  // face-plate steel
                Hair = new Color32(58, 62, 76, 255),    // helm dome
                Tunic = new Color32(74, 78, 92, 255), TunicDark = new Color32(44, 47, 58, 255),
                Boots = new Color32(38, 40, 50, 255), Eye = new Color32(235, 228, 205, 255),
                CapeColor = new Color32(120, 26, 32, 255),
                HasHair = true, Visor = true, TabardCross = true, Cape = true,
            });
            var gruntFrames = MakeCharacterFrames("Grunt", 32, new CharacterSpec
            {
                Skin = new Color32(204, 82, 70, 255),
                Tunic = new Color32(122, 48, 44, 255), TunicDark = new Color32(82, 30, 28, 255),
                Boots = new Color32(70, 40, 30, 255), Eye = new Color32(244, 212, 92, 255),
                PointyEars = true,
            });
            var archerFrames = MakeCharacterFrames("SkeletonArcher", 32, new CharacterSpec
            {
                Skin = new Color32(228, 222, 206, 255),
                Tunic = new Color32(108, 108, 120, 255), TunicDark = new Color32(74, 74, 86, 255),
                Boots = new Color32(90, 66, 40, 255), Eye = new Color32(28, 28, 36, 255),
                Strap = true,
            });
            var chargerFrames = MakeCharacterFrames("BoarCharger", 32, new CharacterSpec
            {
                Skin = new Color32(228, 142, 58, 255),
                Tunic = new Color32(152, 88, 38, 255), TunicDark = new Color32(104, 58, 24, 255),
                Boots = new Color32(84, 52, 26, 255), Eye = new Color32(50, 30, 20, 255),
                PointyEars = true, Tusks = true, Bulk = 1,
            });
            var bruteFrames = MakeCharacterFrames("OgreBrute", 40, new CharacterSpec
            {
                Skin = new Color32(156, 98, 192, 255),
                Tunic = new Color32(96, 52, 128, 255), TunicDark = new Color32(62, 32, 84, 255),
                Boots = new Color32(60, 38, 70, 255), Eye = new Color32(240, 230, 120, 255),
                Bulk = 2,
            });
            var bossFrames = MakeCharacterFrames("Warden", 64, new CharacterSpec
            {
                Skin = new Color32(88, 70, 110, 255), Hair = new Color32(56, 38, 80, 255),
                Tunic = new Color32(70, 46, 98, 255), TunicDark = new Color32(40, 24, 58, 255),
                Boots = new Color32(38, 26, 52, 255), Eye = new Color32(255, 72, 58, 255),
                HasHair = true, Horns = true, Cape = true, Bulk = 2,
            });
            foreach (var stale in new[] { "Player", "EnemyGrunt", "EnemyBrute", "EnemyArcher", "EnemyCharger", "Boss" })
                AssetDatabase.DeleteAsset(SpritesFolder + "/" + stale + ".png"); // pre-model placeholders

            // --- Other sprites ---
            var heartSprite = MakeSprite("Heart", 16, 16, HeartShape(16, new Color32(235, 64, 92, 255)));
            var coinSprite = MakeSprite("Coin", 16, 16,
                Disc(16, new Color32(245, 200, 66, 255), new Color32(160, 120, 20, 255)));
            var slashSprite = MakeSprite("Slash", 32, 16, SlashShape(32, 16));
            var arrowSprite = MakeSprite("Arrow", 16, 6, ArrowShape(16, 6));
            var boltSprite = MakeSprite("EnemyBolt", 10, 10,
                Disc(10, new Color32(240, 90, 80, 255), new Color32(150, 30, 30, 255)));
            var keySprite = MakeSprite("BossKey", 16, 16, KeyShape());
            var doorSprite = MakeSprite("Door", 64, 64, DoorShape(64));
            var floorSprite = MakeSprite("FloorStone", 32, 32, StoneFloor());
            var mossSprite = MakeSprite("FloorMossy", 32, 32, MossyFloor());
            var carpetSprite = MakeSprite("Carpet", 32, 32, CarpetPattern());
            var wallSprite = MakeSprite("WallTile", 32, 32, BrickPattern());
            var wallTopSprite = MakeSprite("WallTop", 32, 32, WallTopPattern());
            var spikesUpSprite = MakeSprite("SpikesUp", 32, 32, SpikesUpPattern());
            var spikesDownSprite = MakeSprite("SpikesDown", 32, 32, SpikesDownPattern());
            var flameOrbSprite = MakeSprite("FlameOrb", 16, 16, FlameOrbPattern());
            var plateUpSprite = MakeSprite("PlateUp", 20, 20, PlatePattern(false));
            var plateDownSprite = MakeSprite("PlateDown", 20, 20, PlatePattern(true));
            var pushBlockSprite = MakeSpriteBuffer("PushBlock", 30, 30, PaintPushBlock(30));
            var switchIdleSprite = MakeSprite("SwitchIdle", 20, 20, SwitchPattern(false));
            var switchPressedSprite = MakeSprite("SwitchPressed", 20, 20, SwitchPattern(true));
            var crackSprite = MakeSprite("DecorCrack", 32, 32, CrackDecor());
            var rubbleSprite = MakeSprite("DecorRubble", 32, 32, RubbleDecor());
            var bonesSprite = MakeSprite("DecorBones", 32, 32, BonesDecor());
            var torchSprite = MakeSprite("Torch", 16, 16, TorchSprite());
            var potSprite = MakeSpriteBuffer("Pot", 16, 16, PaintPot(16));
            var bootsSprite = MakeSpriteBuffer("SwiftBoots", 16, 16, PaintBoots(16));
            var pedestalSprite = MakeSpriteBuffer("Pedestal", 24, 24, PaintPedestal(24));
            var bombSprite = MakeSpriteBuffer("Bomb", 16, 16, PaintBomb(16));
            var swordSprite = MakeSpriteBuffer("MasterSword", 16, 16, PaintSword(16));
            var bowSprite = MakeSpriteBuffer("GoldenBow", 16, 16, PaintBow(16));
            var explosionSprite = MakeSprite("Explosion", 32, 32, ExplosionShape(32));
            var puffSprite = MakeSprite("Puff", 24, 24, PuffShape(24));
            var crackedWallSprite = MakeSprite("CrackedWall", 64, 64, CrackedWallShape());

            // --- Tiles (per-room floor themes are tints over the same stone sprite) ---
            var floorHub = CreateTile("FloorHub", floorSprite, Tile.ColliderType.None, new Color(1f, 0.94f, 0.82f));
            var floorGuard = CreateTile("FloorGuard", floorSprite, Tile.ColliderType.None, new Color(0.92f, 0.92f, 0.96f));
            var floorGallery = CreateTile("FloorGallery", mossSprite, Tile.ColliderType.None, Color.white);
            var floorPen = CreateTile("FloorPen", floorSprite, Tile.ColliderType.None, new Color(1f, 0.88f, 0.66f));
            var floorWar = CreateTile("FloorWar", floorSprite, Tile.ColliderType.None, new Color(0.74f, 0.8f, 0.92f));
            var floorLair = CreateTile("FloorLair", floorSprite, Tile.ColliderType.None, new Color(0.52f, 0.44f, 0.58f));
            var floorVault = CreateTile("FloorVault", floorSprite, Tile.ColliderType.None, new Color(1f, 0.93f, 0.62f));
            var carpetTile = CreateTile("Carpet", carpetSprite, Tile.ColliderType.None, Color.white);
            var wallTile = CreateTile("Wall", wallSprite, Tile.ColliderType.Grid, Color.white);
            var wallLairTile = CreateTile("WallLair", wallSprite, Tile.ColliderType.Grid, new Color(0.62f, 0.52f, 0.66f));
            var wallTopTile = CreateTile("WallTop", wallTopSprite, Tile.ColliderType.Grid, Color.white);
            var wallTopLairTile = CreateTile("WallTopLair", wallTopSprite, Tile.ColliderType.Grid, new Color(0.62f, 0.52f, 0.66f));
            var crackTile = CreateTile("DecorCrack", crackSprite, Tile.ColliderType.None, Color.white);
            var rubbleTile = CreateTile("DecorRubble", rubbleSprite, Tile.ColliderType.None, Color.white);
            var bonesTile = CreateTile("DecorBones", bonesSprite, Tile.ColliderType.None, Color.white);
            AssetDatabase.DeleteAsset(TilesFolder + "/Ground.asset");      // superseded by themed floors
            AssetDatabase.DeleteAsset(SpritesFolder + "/GroundTile.png");

            // --- Animator (parameters wired now; swap in real sprite sheets later) ---
            string controllerPath = AnimationsFolder + "/Player.controller";
            var playerAnimator = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (playerAnimator == null)
            {
                playerAnimator = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
                playerAnimator.AddParameter("MoveX", AnimatorControllerParameterType.Float);
                playerAnimator.AddParameter("MoveY", AnimatorControllerParameterType.Float);
                playerAnimator.AddParameter("Speed", AnimatorControllerParameterType.Float);
                playerAnimator.layers[0].stateMachine.AddState("Locomotion");
            }

            // --- Data assets ---
            var gruntStats = CreateEnemyStats("GruntStats", s =>
            {
                s.moveSpeed = 3.2f; s.maxHealth = 4; s.aggroRadius = 7f;
                s.contactDamage = 1; s.attackRange = 1.15f; s.attackCooldown = 1f; s.knockbackForce = 5f;
            });
            var bruteStats = CreateEnemyStats("BruteStats", s =>
            {
                s.moveSpeed = 1.9f; s.maxHealth = 8; s.aggroRadius = 6f;
                s.contactDamage = 2; s.attackRange = 1.35f; s.attackCooldown = 1.5f; s.knockbackForce = 8f;
            });
            var archerStats = CreateEnemyStats("ArcherStats", s =>
            {
                s.moveSpeed = 2.8f; s.maxHealth = 2; s.aggroRadius = 9.5f;
                s.contactDamage = 1; s.attackRange = 6.5f; s.attackCooldown = 1.4f; s.knockbackForce = 3f;
                s.projectileSpeed = 7f; s.minDistance = 3.5f;
            });
            var chargerStats = CreateEnemyStats("ChargerStats", s =>
            {
                s.moveSpeed = 3.4f; s.maxHealth = 3; s.aggroRadius = 8f;
                s.contactDamage = 1; s.attackRange = 1f; s.attackCooldown = 1f; s.knockbackForce = 6f;
                s.chargeRange = 4.5f; s.windupTime = 0.5f; s.chargeSpeed = 11f;
                s.chargeDuration = 0.45f; s.recoverTime = 0.7f;
            });
            var bossStats = CreateEnemyStats("BossStats", s =>
            {
                s.moveSpeed = 2.6f; s.maxHealth = 30; s.aggroRadius = 99f;
                s.contactDamage = 2; s.attackRange = 1.6f; s.attackCooldown = 1.2f; s.knockbackForce = 9f;
                s.projectileSpeed = 6.5f;
                s.windupTime = 0.7f; s.chargeSpeed = 12f; s.chargeDuration = 0.5f; s.recoverTime = 0.8f;
            });
            var coinItem = CreateItem("CoinItem", ItemType.Coin, 1);
            var heartItem = CreateItem("HeartItem", ItemType.Heal, 2);
            var keyItem = CreateItem("BossKeyItem", ItemType.BossKey, 1);

            AssetDatabase.SaveAssets(); // flush all data assets before anything references them

            // --- Prefabs ---
            var hitboxPrefab = BuildHitboxPrefab(slashSprite);
            var arrowPrefab = BuildProjectilePrefab("Arrow", arrowSprite, 0.1f, 1, 2.5f, Faction.Enemy, 0.8f);
            var boltPrefab = BuildProjectilePrefab("EnemyBolt", boltSprite, 0.14f, 1, 3.5f, Faction.Player, 3f);
            var sparkleFxPrefab = BuildPuffPrefab("CollectSparkle", puffSprite, new Color(1f, 0.9f, 0.5f), 0.18f, 0.25f, 0.6f);
            var coinPickupPrefab = BuildPickupPrefab("CoinPickup", coinSprite, coinItem, sparkleFxPrefab);
            var heartPickupPrefab = BuildPickupPrefab("HeartPickup", heartSprite, heartItem, sparkleFxPrefab);
            var keyPickupPrefab = BuildPickupPrefab("BossKeyPickup", keySprite, keyItem, sparkleFxPrefab);
            var explosionFxPrefab = BuildExplosionFxPrefab(explosionSprite);
            var bombPrefab = BuildBombPrefab(bombSprite, explosionFxPrefab);
            var deathPuffPrefab = BuildPuffPrefab("DeathPuff", puffSprite, Color.white, 0.28f, 0.5f, 1.3f);
            var potPuffPrefab = BuildPuffPrefab("PotPuff", puffSprite, new Color(1f, 0.86f, 0.72f), 0.25f, 0.4f, 1.05f);
            var potPrefab = BuildPotPrefab(potSprite, coinPickupPrefab, heartPickupPrefab, potPuffPrefab);
            var playerPrefab = BuildPlayerPrefab(heroFrames, playerAnimator, hitboxPrefab, arrowPrefab, bombPrefab);

            var gruntPrefab = BuildEnemyPrefab<EnemyAI>("EnemyGrunt", gruntFrames, 0.42f,
                gruntStats, coinPickupPrefab, 0.5f, deathPuffPrefab);
            var brutePrefab = BuildEnemyPrefab<EnemyAI>("EnemyBrute", bruteFrames, 0.55f,
                bruteStats, heartPickupPrefab, 0.6f, deathPuffPrefab);
            var archerPrefab = BuildEnemyPrefab<EnemyArcher>("EnemyArcher", archerFrames, 0.4f,
                archerStats, coinPickupPrefab, 0.6f, deathPuffPrefab,
                archer => SetObjectField(archer, "projectilePrefab", boltPrefab.GetComponent<Projectile>()));
            var chargerPrefab = BuildEnemyPrefab<EnemyCharger>("EnemyCharger", chargerFrames, 0.42f,
                chargerStats, coinPickupPrefab, 0.6f, deathPuffPrefab);
            var bossPrefab = BuildEnemyPrefab<BossAI>("Boss", bossFrames, 0.85f,
                bossStats, null, 0f, deathPuffPrefab, boss =>
                {
                    SetObjectField(boss, "boltPrefab", boltPrefab.GetComponent<Projectile>());
                    SetObjectField(boss, "minionPrefab", gruntPrefab);
                }, knockbackable: false, invincibility: 0.35f);

            // --- SFX (generated chiptune WAVs, array order must match SfxId) ---
            var sfxClips = new[]
            {
                MakeSfx("Sword", 0.12f, t => Sq(t, Mathf.Lerp(500f, 180f, t / 0.12f)) * Mathf.Exp(-t * 22f)),
                MakeSfx("Bow", 0.12f, t => Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(700f, 1150f, t / 0.12f) * t) * Mathf.Exp(-t * 25f)),
                MakeSfx("Dash", 0.15f, t => NoiseW(t) * (1f - t / 0.15f) * 0.7f),
                MakeSfx("PlayerHurt", 0.18f, t => (Sq(t, 150f) * 0.7f + NoiseW(t) * 0.35f) * Mathf.Exp(-t * 16f)),
                MakeSfx("EnemyHurt", 0.1f, t => Sq(t, 280f) * Mathf.Exp(-t * 30f)),
                MakeSfx("EnemyDeath", 0.28f, t => Sq(t, Mathf.Lerp(380f, 90f, t / 0.28f)) * Mathf.Exp(-t * 9f)),
                MakeSfx("Coin", 0.14f, t => Mathf.Sin(2f * Mathf.PI * (t < 0.06f ? 988f : 1319f) * t) * Mathf.Exp(-t * 18f)),
                MakeSfx("Heart", 0.26f, Chiptune(0.085f, 2, 523f, 659f, 784f)),
                MakeSfx("Key", 0.36f, Chiptune(0.115f, 1, 1047f, 1319f, 1568f)),
                MakeSfx("DoorOpen", 0.35f, t => (SawW(t, 65f) * 0.5f + NoiseW(t) * 0.3f) * Mathf.Clamp01(t / 0.05f) * Mathf.Exp(-t * 7f)),
                MakeSfx("DoorSlam", 0.2f, t => (NoiseW(t) * 0.6f + Sq(t, 55f) * 0.6f) * Mathf.Exp(-t * 18f)),
                MakeSfx("Locked", 0.12f, t => Sq(t, 110f) * Mathf.Exp(-t * 28f)),
                MakeSfx("PotBreak", 0.14f, t => NoiseW(t) * Mathf.Exp(-t * 26f) * (1f + Sq(t, 38f) * 0.3f)),
                MakeSfx("Roar", 0.6f, t => (SawW(t, Mathf.Lerp(170f, 65f, t / 0.6f)) * 0.7f + NoiseW(t) * 0.25f) * Mathf.Clamp01(t * 8f) * Mathf.Exp(-t * 4f)),
                MakeSfx("Cleared", 0.45f, Chiptune(0.14f, 0, 523f, 659f, 784f)),
                MakeSfx("Victory", 0.78f, Chiptune(0.18f, 0, 523f, 659f, 784f, 1047f)),
                MakeSfx("Explosion", 0.5f, t =>
                    (NoiseW(t) * 0.7f + Sq(t, Mathf.Lerp(90f, 45f, t / 0.5f)) * 0.5f) * Mathf.Exp(-t * 8f)),
                MakeSfx("Heartbeat", 0.45f, t =>
                {
                    float Thump(float lt) => lt < 0f ? 0f : Mathf.Sin(2f * Mathf.PI * 58f * lt) * Mathf.Exp(-lt * 30f);
                    return Thump(t) * 0.9f + Thump(t - 0.22f) * 0.6f;
                }),
                MakeSfx("PlayerDeath", 0.95f, Chiptune(0.22f, 0, 392f, 330f, 262f, 196f)),
            };

            // --- Music (loopable beds; drone frequencies complete whole cycles per loop) ---
            var dungeonMusic = MakeSfx("MusicDungeon", 24f, DungeonMusic());
            var bossMusic = MakeSfx("MusicBoss", 16f, BossMusic());

            // --- World ---
            BuildCamera();
            BuildGlobalLight();
            var maps = BuildTilemaps();

            // Rooms: floor theme, wall, pillar cover, and decor scatter per room.
            var hubDecor = new[] { (crackTile, 0.03f), (rubbleTile, 0.02f) };
            PaintRoom(maps, new Vector2Int(0, 0), floorHub, wallTile,
                new[] { new Vector2Int(4, 3), new Vector2Int(18, 3), new Vector2Int(4, 9), new Vector2Int(18, 9) });
            PaintRoom(maps, new Vector2Int(-2, 0), floorGuard, wallTile, null);  // Guard Hall
            PaintRoom(maps, new Vector2Int(-2, 1), floorGallery, wallTile,
                new[] { new Vector2Int(6, 5), new Vector2Int(16, 7) });          // Archers' Gallery
            PaintRoom(maps, new Vector2Int(2, 0), floorPen, wallTile, null);     // Charger Pen
            PaintRoom(maps, new Vector2Int(2, 1), floorWar, wallTile,
                new[] { new Vector2Int(6, 7), new Vector2Int(16, 5) });          // War Room
            PaintRoom(maps, new Vector2Int(0, 1), floorLair, wallLairTile, null);
            PaintRoom(maps, new Vector2Int(-3, 0), floorVault, wallTile, null);  // Hidden Vault
            PaintHallway(maps, new Vector2Int(-1, 0), floorHub, wallTile);       // West Hall
            PaintHallway(maps, new Vector2Int(1, 0), floorHub, wallTile);        // East Hall

            // Red carpet runner from the hub's heart to the Warden's door.
            for (int y = 3; y <= 12; y++)
            {
                maps.Ground.SetTile(new Vector3Int(11, y, 0), carpetTile);
                maps.Ground.SetTile(new Vector3Int(12, y, 0), carpetTile);
            }
            // Carpet runners down both hallways.
            foreach (int hallOriginX in new[] { -24, 24 })
                for (int x = 1; x <= 22; x++)
                {
                    maps.Ground.SetTile(new Vector3Int(hallOriginX + x, 6, 0), carpetTile);
                    maps.Ground.SetTile(new Vector3Int(hallOriginX + x, 7, 0), carpetTile);
                }

            ScatterDecor(maps, new Vector2Int(0, 0), carpetTile, hubDecor);
            ScatterDecor(maps, new Vector2Int(-2, 0), carpetTile, new[] { (crackTile, 0.04f), (rubbleTile, 0.03f) });
            ScatterDecor(maps, new Vector2Int(-2, 1), carpetTile, new[] { (crackTile, 0.03f), (rubbleTile, 0.02f) });
            ScatterDecor(maps, new Vector2Int(2, 0), carpetTile, new[] { (rubbleTile, 0.05f), (crackTile, 0.02f) });
            ScatterDecor(maps, new Vector2Int(2, 1), carpetTile, new[] { (crackTile, 0.04f), (rubbleTile, 0.02f), (bonesTile, 0.02f) });
            ScatterDecor(maps, new Vector2Int(0, 1), carpetTile, new[] { (bonesTile, 0.08f), (crackTile, 0.05f) });
            ScatterDecor(maps, new Vector2Int(-3, 0), carpetTile, new[] { (crackTile, 0.02f) });
            ScatterDecor(maps, new Vector2Int(-1, 0), carpetTile, new[] { (crackTile, 0.03f) });
            ScatterDecor(maps, new Vector2Int(1, 0), carpetTile, new[] { (crackTile, 0.03f) });

            // User-provided vault floor art (Assets/_Project/Art/VaultFloor.png), if present.
            TryPlaceVaultFloorArt(maps);

            // Open archways from the hub into the hallways (no doors — halls never lock).
            CarveGap(maps, floorGuard, new Vector2Int(-1, 6));
            CarveGap(maps, floorGuard, new Vector2Int(23, 6));

            // Doors carve their own gaps. Gap origin = bottom-left cell of the 2x2 opening.
            var doorHubW1 = CreateDoor("Door_WestHall_GuardHall", maps, floorGuard, doorSprite, new Vector2Int(-25, 6));
            var doorHubE1 = CreateDoor("Door_EastHall_ChargerPen", maps, floorGuard, doorSprite, new Vector2Int(47, 6));
            var doorHubBoss = CreateDoor("Door_Hub_Boss", maps, floorGuard, doorSprite, new Vector2Int(11, 13));
            var doorW1W2 = CreateDoor("Door_GuardHall_Gallery", maps, floorGuard, doorSprite, new Vector2Int(-37, 13));
            var doorE1E2 = CreateDoor("Door_ChargerPen_WarRoom", maps, floorGuard, doorSprite, new Vector2Int(59, 13));
            doorHubBoss.initialState = DoorState.KeyLocked;

            // Bombable wall between the Guard Hall and the Hidden Vault.
            CreateCrackedWall(maps, floorGuard, crackedWallSprite, new Vector2Int(-49, 6));

            // Pseudo-3D pass: wall cells with more wall below them become dark "tops";
            // cells meeting open floor keep the brick face. Must run after all carving.
            ApplyWallDepth(maps, wallLairTile, wallTopTile, wallTopLairTile);
            BuildWallColliders(maps);

            // --- Hallway spike traps (staggered offsets keep a safe path open) ---
            var spikesParent = new GameObject("Spikes").transform;
            foreach (int hallOriginX in new[] { -24, 24 })
                foreach (var (col, baseOffset) in new[] { (8, 0f), (15, 1.3f) })
                    for (int row = 4; row <= 9; row++)
                        CreateSpikeTrap(spikesUpSprite, spikesDownSprite,
                            new Vector2(hallOriginX + col + 0.5f, row + 0.5f),
                            baseOffset + (row % 2) * 1.3f, spikesParent);

            // --- Hallway flavor: patrolling flames, pressure plate, push-block puzzle ---
            CreatePatrolFlame(flameOrbSprite, new[]
            {
                new Vector2(-21f, 5.2f), new Vector2(-3.5f, 5.2f),
                new Vector2(-3.5f, 8.8f), new Vector2(-21f, 8.8f),
            }, 0f);
            CreatePatrolFlame(flameOrbSprite, new[]
            {
                new Vector2(27f, 5.2f), new Vector2(44.5f, 5.2f),
                new Vector2(44.5f, 8.8f), new Vector2(27f, 8.8f),
            }, 10f);

            CreatePressurePlate(plateUpSprite, plateDownSprite, new Vector2(-12.5f, 5.5f), coinPickupPrefab);
            CreatePushPuzzle(pushBlockSprite, switchIdleSprite, switchPressedSprite,
                new Vector2(35.5f, 8.5f), new Vector2(35.5f, 4.5f), coinPickupPrefab);

            // --- Torches (flickering Light2D points; red in the lair) ---
            var torchParent = new GameObject("Torches").transform;
            foreach (var p in new Vector2[]
                     {
                         // Great Hall
                         new Vector2(0.5f, 4.5f), new Vector2(0.5f, 9.5f),
                         new Vector2(23.5f, 4.5f), new Vector2(23.5f, 9.5f),
                         new Vector2(9.5f, 13.5f), new Vector2(14.5f, 13.5f),
                         new Vector2(7.5f, 0.5f), new Vector2(16.5f, 0.5f),
                         // Guard Hall
                         new Vector2(-38.5f, 13.5f), new Vector2(-33.5f, 13.5f),
                         new Vector2(-40.5f, 0.5f), new Vector2(-31.5f, 0.5f),
                         new Vector2(-47.5f, 6.5f),
                         // Archers' Gallery
                         new Vector2(-41.5f, 27.5f), new Vector2(-30.5f, 27.5f),
                         new Vector2(-47.5f, 20.5f), new Vector2(-25.5f, 20.5f),
                         // Charger Pen
                         new Vector2(57.5f, 13.5f), new Vector2(62.5f, 13.5f),
                         new Vector2(55.5f, 0.5f), new Vector2(64.5f, 0.5f),
                         new Vector2(71.5f, 6.5f),
                         // War Room
                         new Vector2(53.5f, 27.5f), new Vector2(65.5f, 27.5f),
                         new Vector2(48.5f, 20.5f), new Vector2(71.5f, 20.5f),
                         // Hidden Vault
                         new Vector2(-64.5f, 13.5f), new Vector2(-55.5f, 13.5f),
                         // Hallways
                         new Vector2(-21.5f, 10.5f), new Vector2(-2.5f, 10.5f),
                         new Vector2(26.5f, 10.5f), new Vector2(45.5f, 10.5f),
                     })
                CreateTorch(torchSprite, p, WarmTorch, torchParent);
            foreach (var p in new Vector2[]
                     {
                         // Warden's Lair
                         new Vector2(7.5f, 27.5f), new Vector2(16.5f, 27.5f),
                         new Vector2(0.5f, 20.5f), new Vector2(23.5f, 20.5f),
                         new Vector2(9.5f, 14.5f), new Vector2(14.5f, 14.5f),
                     })
                CreateTorch(torchSprite, p, RedTorch, torchParent);

            // --- Rooms ---
            var hubRoom = CreateRoom("Great Hall", new Vector2Int(0, 0), false, new (GameObject, Vector2)[0]);
            var hallWRoom = CreateRoom("West Hall", new Vector2Int(-1, 0), false, new (GameObject, Vector2)[0]);
            var hallERoom = CreateRoom("East Hall", new Vector2Int(1, 0), false, new (GameObject, Vector2)[0]);
            var w1Room = CreateRoom("Guard Hall", new Vector2Int(-2, 0), false, new[]
            {
                (gruntPrefab, new Vector2(6f, 4f)),
                (gruntPrefab, new Vector2(18f, 4f)),
                (gruntPrefab, new Vector2(12f, 10f)),
            });
            var w2Room = CreateRoom("Archers' Gallery", new Vector2Int(-2, 1), false, new[]
            {
                (archerPrefab, new Vector2(6f, 11f)),
                (archerPrefab, new Vector2(18f, 11f)),
                (gruntPrefab, new Vector2(12f, 4f)),
            });
            var e1Room = CreateRoom("Charger Pen", new Vector2Int(2, 0), false, new[]
            {
                (chargerPrefab, new Vector2(6f, 4f)),
                (chargerPrefab, new Vector2(18f, 10f)),
                (chargerPrefab, new Vector2(18f, 4f)),
            });
            var e2Room = CreateRoom("War Room", new Vector2Int(2, 1), false, new[]
            {
                (brutePrefab, new Vector2(12f, 7f)),
                (archerPrefab, new Vector2(5f, 11f)),
                (archerPrefab, new Vector2(19f, 11f)),
            });
            var bossRoom = CreateRoom("Warden's Lair", new Vector2Int(0, 1), true, new[]
            {
                (bossPrefab, new Vector2(12f, 9f)),
            });
            var vaultRoom = CreateRoom("Hidden Vault", new Vector2Int(-3, 0), false, new (GameObject, Vector2)[0]);

            hubRoom.doors = new Door[0]; // the hub never locks
            vaultRoom.doors = new Door[0];
            hallWRoom.doors = new Door[0];
            hallERoom.doors = new Door[0];
            w1Room.doors = new[] { doorHubW1, doorW1W2 };
            w2Room.doors = new[] { doorW1W2 };
            e1Room.doors = new[] { doorHubE1, doorE1E2 };
            e2Room.doors = new[] { doorE1E2 };
            bossRoom.doors = new[] { doorHubBoss };

            // --- Player, camera target, Cinemachine ---
            var hubCenter = hubRoom.cameraFocus;
            Spawn(playerPrefab, new Vector3(hubCenter.x, hubCenter.y, 0f));

            var cameraTargetGo = new GameObject("CameraTarget");
            cameraTargetGo.transform.position = new Vector3(hubCenter.x, hubCenter.y, 0f);
            BuildCinemachine(cameraTargetGo.transform, hubCenter);

            // --- Hub supplies ---
            Spawn(heartPickupPrefab, new Vector3(6.5f, 11.5f, 0f));
            Spawn(heartPickupPrefab, new Vector3(17.5f, 11.5f, 0f));
            Spawn(coinPickupPrefab, new Vector3(10.5f, 2.5f, 0f));
            Spawn(coinPickupPrefab, new Vector3(13.5f, 2.5f, 0f));

            // --- Breakable pots (corners, away from spawns and doors) ---
            foreach (var p in new Vector2[]
                     {
                         new Vector2(2.5f, 2.5f), new Vector2(21.5f, 2.5f),     // Great Hall
                         new Vector2(2.5f, 11.5f), new Vector2(21.5f, 11.5f),
                         new Vector2(-46.5f, 2.5f), new Vector2(-26.5f, 11.5f), // Guard Hall
                         new Vector2(-46.5f, 25.5f), new Vector2(-26.5f, 15.5f),// Archers' Gallery
                         new Vector2(49.5f, 11.5f), new Vector2(69.5f, 2.5f),   // Charger Pen
                         new Vector2(49.5f, 15.5f), new Vector2(69.5f, 25.5f),  // War Room
                         new Vector2(1.5f, 15.5f), new Vector2(22.5f, 15.5f),   // Warden's Lair
                         new Vector2(-70.5f, 2.5f), new Vector2(-50.5f, 2.5f),  // Hidden Vault
                         // West Hall alcoves
                         new Vector2(-18.5f, 10.5f), new Vector2(-16.5f, 10.5f),
                         new Vector2(-7.5f, 2.5f), new Vector2(-5.5f, 2.5f),
                         // East Hall alcoves
                         new Vector2(29.5f, 10.5f), new Vector2(31.5f, 10.5f),
                         new Vector2(40.5f, 2.5f), new Vector2(42.5f, 2.5f),
                     })
                Spawn(potPrefab, new Vector3(p.x, p.y, 0f));

            // --- Hallway coins (the economy lane: smash, grab, get rich) ---
            foreach (var c in new Vector2[]
                     {
                         new Vector2(-19.5f, 6.5f), new Vector2(-12.5f, 7.5f), new Vector2(-4.5f, 6.5f),
                         new Vector2(-17.5f, 11.2f), new Vector2(-6.5f, 3.2f),
                         new Vector2(28.5f, 6.5f), new Vector2(35.5f, 7.5f), new Vector2(43.5f, 6.5f),
                         new Vector2(30.5f, 11.2f), new Vector2(41.5f, 3.2f),
                     })
                Spawn(coinPickupPrefab, new Vector3(c.x, c.y, 0f));

            // --- Shop (touch-to-buy pedestals in the Great Hall) ---
            CreateShopPedestal(pedestalSprite, heartSprite, new Vector2(8.5f, 10.5f),
                ShopItemType.HeartContainer, 8, "Heart Container");
            CreateShopPedestal(pedestalSprite, bootsSprite, new Vector2(15.5f, 10.5f),
                ShopItemType.SwiftBoots, 12, "Swift Boots");
            CreateShopPedestal(pedestalSprite, bombSprite, new Vector2(7.5f, 4.5f),
                ShopItemType.Bomb, 5, "Bomb", oneTime: false);

            // --- Hidden Vault loot ---
            CreateGearPedestal(pedestalSprite, swordSprite, new Vector2(-64f, 7f),
                GearType.MasterSword, "Master Sword");
            CreateGearPedestal(pedestalSprite, bowSprite, new Vector2(-56f, 7f),
                GearType.GoldenBow, "Golden Bow");
            Spawn(heartPickupPrefab, new Vector3(-68.5f, 11.5f, 0f));
            Spawn(heartPickupPrefab, new Vector3(-51.5f, 11.5f, 0f));
            Spawn(coinPickupPrefab, new Vector3(-62.5f, 3.5f, 0f));
            Spawn(coinPickupPrefab, new Vector3(-60.5f, 3.5f, 0f));
            Spawn(coinPickupPrefab, new Vector3(-58.5f, 3.5f, 0f));

            // --- Managers & UI ---
            var allRooms = new[] { hubRoom, hallWRoom, hallERoom, w1Room, w2Room, e1Room, e2Room, bossRoom, vaultRoom };
            var secretRooms = new[] { false, false, false, false, false, false, false, false, true };
            var managerGo = new GameObject("DungeonManager");
            var manager = managerGo.AddComponent<DungeonManager>();
            manager.rooms = allRooms;
            manager.keyPickupPrefab = keyPickupPrefab;
            manager.keySpawnPoint = hubCenter + new Vector2(0f, -1.5f);
            manager.cameraTarget = cameraTargetGo.transform;

            var audioGo = new GameObject("AudioManager");
            var audioSource = audioGo.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            audioGo.AddComponent<AudioManager>().clips = sfxClips;
            var music = audioGo.AddComponent<MusicManager>();
            music.dungeonLoop = dungeonMusic;
            music.bossLoop = bossMusic;

            BuildUI(heartSprite, keySprite, bombSprite,
                Array.ConvertAll(allRooms, r => r.cameraFocus),
                Array.ConvertAll(allRooms, r => r.isBossRoom),
                secretRooms);
            var gameManagerGo = new GameObject("GameManager");
            gameManagerGo.AddComponent<GameManager>();
            gameManagerGo.AddComponent<HitStop>();

            // --- Save ---
            string scenePath = ScenesFolder + "/Dungeon.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("SceneBootstrap: BOOTSTRAP OK — dungeon saved to " + scenePath);
        }

        /// Standalone macOS build (the dungeon scene is the entire game).
        [MenuItem("Tools/TopDownRPG/Build macOS Player")]
        public static void BuildMacPlayer() =>
            BuildPlayer(BuildTarget.StandaloneOSX, "Builds/TopDownRPG.app");

        [MenuItem("Tools/TopDownRPG/Build Windows Player")]
        public static void BuildWindowsPlayer() =>
            BuildPlayer(BuildTarget.StandaloneWindows64, "Builds/Windows/TopDownRPG.exe");

        private static void BuildPlayer(BuildTarget target, string outputPath)
        {
            PlayerSettings.productName = "TopDownRPG";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenesFolder + "/Dungeon.unity" },
                locationPathName = outputPath,
                target = target,
                options = BuildOptions.None,
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException(
                    $"Player build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            Debug.Log($"SceneBootstrap: BUILD OK — {report.summary.outputPath} " +
                      $"({report.summary.totalSize / (1024f * 1024f):F0} MB)");
        }

        // ---------- Scene pieces ----------

        private static void BuildCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 7f; // one room (24x14 tiles) fills the view
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.04f, 0.04f, 0.06f);
            go.transform.position = new Vector3(12f, 7f, -10f);
            go.AddComponent<AudioListener>();
            go.AddComponent<CinemachineBrain>();
            go.AddComponent<CameraShake>();
        }

        private static void BuildGlobalLight()
        {
            // Dim, cool ambient; torches carry the warmth.
            var go = new GameObject("Global Light 2D");
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 0.45f;
            light.color = new Color(0.72f, 0.75f, 0.95f);
        }

        private static void CreateTorch(Sprite sprite, Vector2 position, Color lightColor, Transform parent)
        {
            var go = new GameObject("Torch");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(position.x, position.y, 0f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 6;
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.pointLightOuterRadius = 4.5f;
            light.pointLightInnerRadius = 0.4f;
            light.intensity = 1.05f;
            light.color = lightColor;
            go.AddComponent<TorchFlicker>();
        }

        private static void BuildCinemachine(Transform followTarget, Vector2 startCenter)
        {
            var go = new GameObject("CinemachineCamera");
            go.transform.position = new Vector3(startCenter.x, startCenter.y, -10f);
            var vcam = go.AddComponent<CinemachineCamera>();
            vcam.Follow = followTarget;
            vcam.Lens.OrthographicSize = 7f;
            var composer = go.AddComponent<CinemachinePositionComposer>();
            composer.Damping = new Vector3(1.2f, 1.2f, 1f); // smooth slide between rooms
        }

        private struct DungeonMaps
        {
            public Tilemap Ground;
            public Tilemap Decor;
            public Tilemap Walls;
        }

        private static DungeonMaps BuildTilemaps()
        {
            var gridGo = new GameObject("Grid");
            gridGo.AddComponent<Grid>();

            var ground = CreateTilemapLayer(gridGo.transform, "Ground", 0);
            var decor = CreateTilemapLayer(gridGo.transform, "Decor", 1);

            var walls = CreateTilemapLayer(gridGo.transform, "Walls", 2);
            var wallsGo = walls.gameObject;
            var wallsBody = wallsGo.AddComponent<Rigidbody2D>();
            wallsBody.bodyType = RigidbodyType2D.Static;
            // NOTE: no TilemapCollider2D here. Batch-built tilemap/composite colliders
            // produced ZERO runtime shapes (proven by PlayMode WallCollisionTests across
            // two fix attempts). BuildWallColliders() emits plain BoxCollider2D strips
            // after painting instead — the collider type that demonstrably works.

            return new DungeonMaps { Ground = ground, Decor = decor, Walls = walls };
        }

        private static Tilemap CreateTilemapLayer(Transform parent, string name, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tilemap = go.AddComponent<Tilemap>();
            var renderer = go.AddComponent<TilemapRenderer>();
            renderer.sortingOrder = sortingOrder;
            return tilemap;
        }

        private static void PaintRoom(DungeonMaps maps, Vector2Int grid, Tile floor, Tile wall, Vector2Int[] pillars)
        {
            int ox = grid.x * RoomW, oy = grid.y * RoomH;
            for (int x = 0; x < RoomW; x++)
            for (int y = 0; y < RoomH; y++)
            {
                var cell = new Vector3Int(ox + x, oy + y, 0);
                maps.Ground.SetTile(cell, floor);
                if (x == 0 || x == RoomW - 1 || y == 0 || y == RoomH - 1)
                    maps.Walls.SetTile(cell, wall);
            }

            if (pillars == null) return;
            foreach (var pillar in pillars)
                for (int dx = 0; dx < 2; dx++)
                for (int dy = 0; dy < 2; dy++)
                    maps.Walls.SetTile(new Vector3Int(ox + pillar.x + dx, oy + pillar.y + dy, 0), wall);
        }

        private static void ScatterDecor(DungeonMaps maps, Vector2Int grid, Tile carpetTile, (Tile tile, float density)[] decor)
        {
            var rng = new System.Random(grid.x * 7919 + grid.y * 104729 + 13);
            int ox = grid.x * RoomW, oy = grid.y * RoomH;
            for (int x = 1; x < RoomW - 1; x++)
            for (int y = 1; y < RoomH - 1; y++)
            {
                var cell = new Vector3Int(ox + x, oy + y, 0);
                if (maps.Walls.GetTile(cell) != null) continue;          // pillars
                if (maps.Ground.GetTile(cell) == carpetTile) continue;   // keep the carpet clean

                double roll = rng.NextDouble();
                foreach (var (tile, density) in decor)
                {
                    if (roll < density)
                    {
                        maps.Decor.SetTile(cell, tile);
                        break;
                    }
                    roll -= density;
                }
            }
        }

        /// Solid physics for every wall cell as merged horizontal BoxCollider2D runs
        /// on the Walls object's static rigidbody. Must run after all painting/carving.
        private static void BuildWallColliders(DungeonMaps maps)
        {
            var wallsGo = maps.Walls.gameObject;
            var bounds = maps.Walls.cellBounds;
            int count = 0;
            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                int runStart = 0, runLength = 0;
                for (int x = bounds.xMin; x <= bounds.xMax; x++)
                {
                    bool wall = x < bounds.xMax && maps.Walls.GetTile(new Vector3Int(x, y, 0)) != null;
                    if (wall)
                    {
                        if (runLength == 0) runStart = x;
                        runLength++;
                    }
                    else if (runLength > 0)
                    {
                        var box = wallsGo.AddComponent<BoxCollider2D>();
                        box.offset = new Vector2(runStart + runLength / 2f, y + 0.5f);
                        box.size = new Vector2(runLength, 1f);
                        count++;
                        runLength = 0;
                    }
                }
            }
            Debug.Log($"SceneBootstrap: built {count} wall box colliders");
        }

        private static void ApplyWallDepth(DungeonMaps maps, Tile wallLair, Tile wallTop, Tile wallTopLair)
        {
            foreach (var pos in maps.Walls.cellBounds.allPositionsWithin)
            {
                var tile = maps.Walls.GetTile(pos);
                if (tile == null) continue;
                bool meetsFloorBelow = maps.Walls.GetTile(pos + Vector3Int.down) == null;
                if (meetsFloorBelow) continue; // brick face stays where the wall fronts the floor
                maps.Walls.SetTile(pos, tile == wallLair ? wallTopLair : wallTop);
            }
        }

        /// Narrow corridor room: 6-tile passage between filled wall bands, with two
        /// treasure alcoves cut into the bands (north-west and south-east).
        private static void PaintHallway(DungeonMaps maps, Vector2Int grid, Tile floor, Tile wall)
        {
            int ox = grid.x * RoomW, oy = grid.y * RoomH;
            for (int x = 0; x < RoomW; x++)
            for (int y = 0; y < RoomH; y++)
            {
                var cell = new Vector3Int(ox + x, oy + y, 0);
                maps.Ground.SetTile(cell, floor);
                bool wallCell = x == 0 || x == RoomW - 1 || y <= 3 || y >= 10;
                if (wallCell) maps.Walls.SetTile(cell, wall);
            }

            foreach (var (ax, ay) in new[] { (5, 10), (16, 2) })
                for (int dx = 0; dx < 3; dx++)
                for (int dy = 0; dy < 2; dy++)
                    maps.Walls.SetTile(new Vector3Int(ox + ax + dx, oy + ay + dy, 0), null);
        }

        /// Open a 2x2 passage through a double wall (archways, door frames).
        private static void CarveGap(DungeonMaps maps, Tile gapFloor, Vector2Int gapOrigin)
        {
            for (int dx = 0; dx < 2; dx++)
            for (int dy = 0; dy < 2; dy++)
            {
                var cell = new Vector3Int(gapOrigin.x + dx, gapOrigin.y + dy, 0);
                maps.Walls.SetTile(cell, null);
                maps.Ground.SetTile(cell, gapFloor);
            }
        }

        private static void CreateSpikeTrap(Sprite upSprite, Sprite downSprite, Vector2 position,
            float phaseOffset, Transform parent)
        {
            var go = new GameObject("SpikeTrap");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(position.x, position.y, 0f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = downSprite;
            renderer.sortingOrder = 1;
            var collider = go.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(0.8f, 0.8f);
            var trap = go.AddComponent<SpikeTrap>();
            trap.upSprite = upSprite;
            trap.downSprite = downSprite;
            trap.phaseOffset = phaseOffset;
        }

        private static void CreatePatrolFlame(Sprite sprite, Vector2[] waypoints, float startOffset)
        {
            var go = new GameObject("PatrolFlame");
            go.transform.position = new Vector3(waypoints[0].x, waypoints[0].y, 0f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 6;
            var collider = go.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.35f;
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.pointLightOuterRadius = 3f;
            light.pointLightInnerRadius = 0.3f;
            light.intensity = 0.9f;
            light.color = new Color(1f, 0.6f, 0.3f);
            go.AddComponent<TorchFlicker>();
            var flame = go.AddComponent<PatrolFlame>();
            flame.waypoints = waypoints;
            flame.startOffset = startOffset;
        }

        private static void CreatePressurePlate(Sprite up, Sprite down, Vector2 position, GameObject coinPrefab)
        {
            var go = new GameObject("PressurePlate");
            go.transform.position = new Vector3(position.x, position.y, 0f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = up;
            renderer.sortingOrder = 1;
            var collider = go.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(0.6f, 0.6f);
            var plate = go.AddComponent<PressurePlate>();
            plate.upSprite = up;
            plate.downSprite = down;
            plate.coinPrefab = coinPrefab;
        }

        private static void CreatePushPuzzle(Sprite blockSprite, Sprite switchIdle, Sprite switchPressed,
            Vector2 blockPosition, Vector2 switchPosition, GameObject coinPrefab)
        {
            var switchGo = new GameObject("FloorSwitch");
            switchGo.transform.position = new Vector3(switchPosition.x, switchPosition.y, 0f);
            var switchRenderer = switchGo.AddComponent<SpriteRenderer>();
            switchRenderer.sprite = switchIdle;
            switchRenderer.sortingOrder = 1;
            var switchCollider = switchGo.AddComponent<BoxCollider2D>();
            switchCollider.isTrigger = true;
            switchCollider.size = new Vector2(0.5f, 0.5f);
            var floorSwitch = switchGo.AddComponent<FloorSwitch>();
            floorSwitch.idleSprite = switchIdle;
            floorSwitch.pressedSprite = switchPressed;
            floorSwitch.coinPrefab = coinPrefab;

            var blockGo = new GameObject("PushBlock");
            blockGo.transform.position = new Vector3(blockPosition.x, blockPosition.y, 0f);
            var blockRenderer = blockGo.AddComponent<SpriteRenderer>();
            blockRenderer.sprite = blockSprite;
            blockRenderer.sortingOrder = 3;
            var body = blockGo.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.mass = 4f;
            blockGo.AddComponent<BoxCollider2D>().size = new Vector2(0.92f, 0.92f);
            blockGo.AddComponent<PushBlock>();
        }

        private static void TryPlaceVaultFloorArt(DungeonMaps maps)
        {
            const string artPath = ArtFolder + "/VaultFloor.png";
            if (!File.Exists(Absolute(artPath))) return;

            AssetDatabase.ImportAsset(artPath);
            var importer = AssetImporter.GetAtPath(artPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(artPath);
            if (sprite == null)
            {
                Debug.LogWarning("SceneBootstrap: VaultFloor.png found but couldn't be imported as a sprite.");
                return;
            }

            // Clear scattered decor inside the vault so the picture reads cleanly.
            for (int x = 1; x <= 22; x++)
                for (int y = 1; y <= 12; y++)
                    maps.Decor.SetTile(new Vector3Int(-72 + x, y, 0), null);

            var go = new GameObject("VaultFloorArt");
            go.transform.position = new Vector3(-60f, 7f, 0f); // vault interior center
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 1; // above floor tiles, below walls
            var size = sprite.bounds.size;
            go.transform.localScale = new Vector3(22f / size.x, 12f / size.y, 1f);
            Debug.Log("SceneBootstrap: vault floor art placed from " + artPath);
        }

        private static Door CreateDoor(string name, DungeonMaps maps, Tile gapFloor, Sprite doorSprite, Vector2Int gapOrigin)
        {
            CarveGap(maps, gapFloor, gapOrigin);

            var go = new GameObject(name);
            go.transform.position = new Vector3(gapOrigin.x + 1f, gapOrigin.y + 1f, 0f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = doorSprite;
            renderer.sortingOrder = 3;
            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(2.05f, 2.05f); // overlap the wall stubs: no seam slivers
            return go.AddComponent<Door>();
        }

        private static Room CreateRoom(string name, Vector2Int grid, bool isBoss, (GameObject prefab, Vector2 local)[] spawns)
        {
            var origin = new Vector2(grid.x * RoomW, grid.y * RoomH);
            var center = origin + new Vector2(RoomW / 2f, RoomH / 2f);

            var go = new GameObject("Room_" + name.Replace(" ", "").Replace("'", ""));
            go.transform.position = center;
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            // Full interior, wall to wall: an inset trigger leaves a perimeter lane
            // players can hug to bypass room activation entirely. Doors handle the
            // "don't slam on the player" case themselves (deferred collider).
            trigger.size = new Vector2(RoomW - 2f, RoomH - 2f);

            var room = go.AddComponent<Room>();
            room.roomName = name;
            room.isBossRoom = isBoss;
            room.cameraFocus = center;
            room.enemyPrefabs = new GameObject[spawns.Length];
            room.spawnPoints = new Vector2[spawns.Length];
            for (int i = 0; i < spawns.Length; i++)
            {
                room.enemyPrefabs[i] = spawns[i].prefab;
                room.spawnPoints[i] = origin + spawns[i].local;
            }
            return room;
        }

        private static void BuildUI(Sprite heartSprite, Sprite keySprite, Sprite bombSprite,
            Vector2[] roomFoci, bool[] bossFlags, bool[] secretFlags)
        {
            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Hearts (top-left)
            var healthGo = new GameObject("HealthBar", typeof(RectTransform));
            var healthRect = (RectTransform)healthGo.transform;
            healthRect.SetParent(canvasGo.transform, false);
            healthRect.anchorMin = healthRect.anchorMax = new Vector2(0f, 1f);
            healthRect.pivot = new Vector2(0f, 1f);
            healthRect.anchoredPosition = new Vector2(24f, -24f);
            var healthBar = healthGo.AddComponent<HealthBarUI>();
            SetObjectField(healthBar, "heartSprite", heartSprite);

            // Boss key icon (right of the hearts, visible only while carried)
            var keyGo = new GameObject("KeyIcon", typeof(RectTransform));
            var keyRect = (RectTransform)keyGo.transform;
            keyRect.SetParent(canvasGo.transform, false);
            keyRect.anchorMin = keyRect.anchorMax = new Vector2(0f, 1f);
            keyRect.pivot = new Vector2(0f, 1f);
            keyRect.anchoredPosition = new Vector2(390f, -24f);
            keyRect.sizeDelta = new Vector2(44f, 44f);
            var keyImage = keyGo.AddComponent<Image>();
            keyImage.sprite = keySprite;
            keyGo.AddComponent<KeyIconUI>();

            // Coin counter (top-right)
            var coinGo = new GameObject("CoinCounter", typeof(RectTransform));
            var coinRect = (RectTransform)coinGo.transform;
            coinRect.SetParent(canvasGo.transform, false);
            coinRect.anchorMin = coinRect.anchorMax = new Vector2(1f, 1f);
            coinRect.pivot = new Vector2(1f, 1f);
            coinRect.anchoredPosition = new Vector2(-24f, -24f);
            coinRect.sizeDelta = new Vector2(320f, 48f);
            var coinText = coinGo.AddComponent<Text>();
            coinText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            coinText.fontSize = 36;
            coinText.alignment = TextAnchor.UpperRight;
            coinText.color = Color.white;
            coinText.text = "Coins: 0";
            coinGo.AddComponent<CoinCounterUI>();

            // Minimap (under the coin counter)
            var minimapGo = new GameObject("Minimap", typeof(RectTransform));
            var minimapRect = (RectTransform)minimapGo.transform;
            minimapRect.SetParent(canvasGo.transform, false);
            minimapRect.anchorMin = minimapRect.anchorMax = new Vector2(1f, 1f);
            minimapRect.pivot = new Vector2(1f, 1f);
            minimapRect.anchoredPosition = new Vector2(-24f, -86f);
            var minimap = minimapGo.AddComponent<MinimapUI>();
            minimap.roomFoci = roomFoci;
            minimap.bossFlags = bossFlags;
            minimap.secretFlags = secretFlags;

            // Transient messages (center, upper third)
            var messageGo = new GameObject("Message", typeof(RectTransform));
            var messageRect = (RectTransform)messageGo.transform;
            messageRect.SetParent(canvasGo.transform, false);
            messageRect.anchorMin = messageRect.anchorMax = new Vector2(0.5f, 0.5f);
            messageRect.pivot = new Vector2(0.5f, 0.5f);
            messageRect.anchoredPosition = new Vector2(0f, 180f);
            messageRect.sizeDelta = new Vector2(1400f, 80f);
            var messageText = messageGo.AddComponent<Text>();
            messageText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            messageText.fontSize = 42;
            messageText.alignment = TextAnchor.MiddleCenter;
            messageText.color = new Color(1f, 0.96f, 0.85f);
            messageGo.AddComponent<MessageUI>();

            // Boss health bar (bottom-center, hidden until the boss spawns)
            var barGo = new GameObject("BossHealthBar", typeof(RectTransform));
            var barRect = (RectTransform)barGo.transform;
            barRect.SetParent(canvasGo.transform, false);
            barRect.anchorMin = barRect.anchorMax = new Vector2(0.5f, 0f);
            barRect.pivot = new Vector2(0.5f, 0f);
            barRect.anchoredPosition = new Vector2(0f, 40f);
            barRect.sizeDelta = new Vector2(520f, 26f);
            var barGroup = barGo.AddComponent<CanvasGroup>();
            var barBg = barGo.AddComponent<Image>();
            barBg.color = new Color(0f, 0f, 0f, 0.55f);

            var fillGo = new GameObject("Fill", typeof(RectTransform));
            var fillRect = (RectTransform)fillGo.transform;
            fillRect.SetParent(barGo.transform, false);
            fillRect.anchorMin = fillRect.anchorMax = new Vector2(0f, 0.5f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.anchoredPosition = new Vector2(10f, 0f);
            fillRect.sizeDelta = new Vector2(500f, 14f);
            var fillImage = fillGo.AddComponent<Image>();
            fillImage.color = new Color(0.85f, 0.2f, 0.2f);

            var barUI = barGo.AddComponent<BossHealthBarUI>();
            barUI.fill = fillRect;
            barUI.group = barGroup;
            barUI.fullWidth = 500f;

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Bomb count (right of the key icon, hidden until owned)
            var bombGo = new GameObject("BombCount", typeof(RectTransform));
            var bombRect = (RectTransform)bombGo.transform;
            bombRect.SetParent(canvasGo.transform, false);
            bombRect.anchorMin = bombRect.anchorMax = new Vector2(0f, 1f);
            bombRect.pivot = new Vector2(0f, 1f);
            bombRect.anchoredPosition = new Vector2(450f, -24f);
            bombRect.sizeDelta = new Vector2(44f, 44f);
            var bombIcon = bombGo.AddComponent<Image>();
            bombIcon.sprite = bombSprite;
            var bombLabelGo = new GameObject("Count", typeof(RectTransform));
            var bombLabelRect = (RectTransform)bombLabelGo.transform;
            bombLabelRect.SetParent(bombGo.transform, false);
            bombLabelRect.anchorMin = bombLabelRect.anchorMax = new Vector2(1f, 0f);
            bombLabelRect.pivot = new Vector2(0f, 0.5f);
            bombLabelRect.anchoredPosition = new Vector2(4f, 8f);
            bombLabelRect.sizeDelta = new Vector2(60f, 36f);
            var bombLabel = bombLabelGo.AddComponent<Text>();
            bombLabel.font = font;
            bombLabel.fontSize = 28;
            bombLabel.color = Color.white;
            var bombUI = bombGo.AddComponent<BombCountUI>();
            bombUI.icon = bombIcon;
            bombUI.countLabel = bombLabel;

            // Run timer + lives lost (top center)
            var runGo = new GameObject("RunHud", typeof(RectTransform));
            var runRect = (RectTransform)runGo.transform;
            runRect.SetParent(canvasGo.transform, false);
            runRect.anchorMin = runRect.anchorMax = new Vector2(0.5f, 1f);
            runRect.pivot = new Vector2(0.5f, 1f);
            runRect.anchoredPosition = new Vector2(0f, -16f);
            runRect.sizeDelta = new Vector2(520f, 34f);
            var runText = runGo.AddComponent<Text>();
            runText.font = font;
            runText.fontSize = 26;
            runText.alignment = TextAnchor.UpperCenter;
            runText.color = new Color(1f, 1f, 1f, 0.75f);
            runGo.AddComponent<RunHudUI>();

            // Boss name banner (center, shown during the Warden's intro)
            var bannerGo = new GameObject("BossBanner", typeof(RectTransform));
            var bannerRect = (RectTransform)bannerGo.transform;
            bannerRect.SetParent(canvasGo.transform, false);
            bannerRect.anchorMin = bannerRect.anchorMax = new Vector2(0.5f, 0.5f);
            bannerRect.pivot = new Vector2(0.5f, 0.5f);
            bannerRect.anchoredPosition = new Vector2(0f, 60f);
            bannerRect.sizeDelta = new Vector2(1200f, 100f);
            var bannerGroup = bannerGo.AddComponent<CanvasGroup>();
            var bannerText = bannerGo.AddComponent<Text>();
            bannerText.font = font;
            bannerText.fontSize = 68;
            bannerText.alignment = TextAnchor.MiddleCenter;
            bannerText.color = new Color(0.92f, 0.3f, 0.25f);
            bannerText.text = "THE  WARDEN";
            var banner = bannerGo.AddComponent<BossBannerUI>();
            banner.group = bannerGroup;
            banner.label = bannerText;

            // Pause menu (ESC / Start)
            var pauseGo = new GameObject("PauseMenu", typeof(RectTransform));
            var pauseRect = (RectTransform)pauseGo.transform;
            pauseRect.SetParent(canvasGo.transform, false);
            pauseRect.anchorMin = Vector2.zero;
            pauseRect.anchorMax = Vector2.one;
            pauseRect.offsetMin = Vector2.zero;
            pauseRect.offsetMax = Vector2.zero;
            var pauseGroup = pauseGo.AddComponent<CanvasGroup>();
            pauseGroup.alpha = 0f;
            var pauseBg = pauseGo.AddComponent<Image>();
            pauseBg.color = new Color(0f, 0f, 0.02f, 0.72f);

            var pausedLabelGo = new GameObject("PausedLabel", typeof(RectTransform));
            var pausedLabelRect = (RectTransform)pausedLabelGo.transform;
            pausedLabelRect.SetParent(pauseGo.transform, false);
            pausedLabelRect.anchorMin = pausedLabelRect.anchorMax = new Vector2(0.5f, 0.5f);
            pausedLabelRect.pivot = new Vector2(0.5f, 0.5f);
            pausedLabelRect.anchoredPosition = new Vector2(0f, 60f);
            pausedLabelRect.sizeDelta = new Vector2(800f, 90f);
            var pausedLabel = pausedLabelGo.AddComponent<Text>();
            pausedLabel.font = font;
            pausedLabel.fontSize = 64;
            pausedLabel.alignment = TextAnchor.MiddleCenter;
            pausedLabel.color = Color.white;
            pausedLabel.text = "PAUSED";

            var pauseHintGo = new GameObject("PauseHint", typeof(RectTransform));
            var pauseHintRect = (RectTransform)pauseHintGo.transform;
            pauseHintRect.SetParent(pauseGo.transform, false);
            pauseHintRect.anchorMin = pauseHintRect.anchorMax = new Vector2(0.5f, 0.5f);
            pauseHintRect.pivot = new Vector2(0.5f, 0.5f);
            pauseHintRect.anchoredPosition = new Vector2(0f, -30f);
            pauseHintRect.sizeDelta = new Vector2(900f, 44f);
            var pauseHint = pauseHintGo.AddComponent<Text>();
            pauseHint.font = font;
            pauseHint.fontSize = 28;
            pauseHint.alignment = TextAnchor.MiddleCenter;
            pauseHint.color = new Color(0.75f, 0.77f, 0.85f);
            pauseHint.text = "ESC  resume        R  abandon run";

            var pauseMenu = pauseGo.AddComponent<PauseMenuUI>();
            pauseMenu.group = pauseGroup;

            // Death fade (above the pause menu, below the title)
            var faderGo = new GameObject("ScreenFader", typeof(RectTransform));
            var faderRect = (RectTransform)faderGo.transform;
            faderRect.SetParent(canvasGo.transform, false);
            faderRect.anchorMin = Vector2.zero;
            faderRect.anchorMax = Vector2.one;
            faderRect.offsetMin = Vector2.zero;
            faderRect.offsetMax = Vector2.zero;
            var faderGroup = faderGo.AddComponent<CanvasGroup>();
            faderGroup.blocksRaycasts = false;
            var faderImage = faderGo.AddComponent<Image>();
            faderImage.color = Color.black;
            var fader = faderGo.AddComponent<ScreenFader>();
            fader.group = faderGroup;

            // Title screen overlay (last child = renders on top of everything)
            var titleGo = new GameObject("TitleScreen", typeof(RectTransform));
            var titleRect = (RectTransform)titleGo.transform;
            titleRect.SetParent(canvasGo.transform, false);
            titleRect.anchorMin = Vector2.zero;
            titleRect.anchorMax = Vector2.one;
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;
            var titleGroup = titleGo.AddComponent<CanvasGroup>();
            var titleBg = titleGo.AddComponent<Image>();
            titleBg.color = new Color(0.02f, 0.02f, 0.05f, 0.96f);

            Text TitleLine(string name, string content, float y, int size, Color color)
            {
                var lineGo = new GameObject(name, typeof(RectTransform));
                var lineRect = (RectTransform)lineGo.transform;
                lineRect.SetParent(titleGo.transform, false);
                lineRect.anchorMin = lineRect.anchorMax = new Vector2(0.5f, 0.5f);
                lineRect.pivot = new Vector2(0.5f, 0.5f);
                lineRect.anchoredPosition = new Vector2(0f, y);
                lineRect.sizeDelta = new Vector2(1700f, size + 30f);
                var lineText = lineGo.AddComponent<Text>();
                lineText.font = font;
                lineText.fontSize = size;
                lineText.alignment = TextAnchor.MiddleCenter;
                lineText.color = color;
                lineText.text = content;
                return lineText;
            }

            TitleLine("Title", "THE WARDEN'S DUNGEON", 150f, 84, new Color(0.95f, 0.8f, 0.45f));
            TitleLine("Subtitle", "Clear the four chambers — claim the key — slay the Warden", 55f, 30,
                new Color(0.85f, 0.85f, 0.9f));
            TitleLine("Controls", "WASD move    SPACE sword    E bow    SHIFT dash    Q bomb", -35f, 26,
                new Color(0.6f, 0.62f, 0.7f));
            var bestText = TitleLine("Leaderboard", "", -125f, 26, new Color(0.95f, 0.8f, 0.45f, 0.85f));
            bestText.rectTransform.sizeDelta = new Vector2(1700f, 190f); // up to 5 leaderboard rows
            var promptText = TitleLine("Prompt", "PRESS ANY KEY", -245f, 38, Color.white);

            var titleUI = titleGo.AddComponent<TitleScreenUI>();
            titleUI.group = titleGroup;
            titleUI.prompt = promptText;
            titleUI.bestLabel = bestText;
        }

        // ---------- Prefabs ----------

        private static GameObject BuildHitboxPrefab(Sprite slashSprite)
        {
            var go = new GameObject("SlashHitbox");
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = slashSprite;
            renderer.sortingOrder = 10;
            var collider = go.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(1f, 0.5f);
            // Kinematic body so the trigger fires against STATIC colliders (pots):
            // Unity never raises trigger events between two rigidbody-less colliders.
            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.useFullKinematicContacts = true;
            var hitbox = go.AddComponent<Hitbox>();
            SetIntField(hitbox, "damage", 2); // sword hits harder than arrows
            go.AddComponent<SwingArc>();      // PlayerCombat configures the sweep on spawn
            return SaveAsPrefab(go, "SlashHitbox");
        }

        private static GameObject BuildProjectilePrefab(string name, Sprite sprite, float colliderRadius,
            int damage, float knockback, Faction targetFaction, float lifetime)
        {
            var go = new GameObject(name);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 7;
            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var collider = go.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = colliderRadius;
            var projectile = go.AddComponent<Projectile>();
            SetIntField(projectile, "damage", damage);
            SetFloatField(projectile, "knockbackForce", knockback);
            SetEnumField(projectile, "targetFaction", (int)targetFaction);
            SetFloatField(projectile, "lifetime", lifetime);
            return SaveAsPrefab(go, name);
        }

        private static GameObject BuildPickupPrefab(string name, Sprite sprite, ItemDefinition item, GameObject collectFx)
        {
            var go = new GameObject(name);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 3;
            var collider = go.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.3f;
            var pickup = go.AddComponent<Pickup>();
            SetObjectField(pickup, "item", item);
            SetObjectField(pickup, "collectFxPrefab", collectFx);
            return SaveAsPrefab(go, name);
        }

        private static GameObject BuildPlayerPrefab(CharacterFrames frames, RuntimeAnimatorController animatorController,
            GameObject hitboxPrefab, GameObject arrowPrefab, GameObject bombPrefab)
        {
            var go = new GameObject("Player");
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = frames.Down[0];
            renderer.sortingOrder = 5;

            AddCharacterBody(go, 0.42f);
            AddSpriteAnimator(go, frames);

            var health = go.AddComponent<Health>();
            SetEnumField(health, "faction", (int)Faction.Player);
            SetIntField(health, "maxHealth", 6);
            SetFloatField(health, "invincibilityDuration", 0.8f);

            var animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = animatorController;

            // Soft lantern glow so the hero reads against the dim dungeon.
            var glow = go.AddComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.pointLightOuterRadius = 3.5f;
            glow.pointLightInnerRadius = 0.3f;
            glow.intensity = 0.5f;
            glow.color = new Color(1f, 0.95f, 0.85f);

            go.AddComponent<PlayerController>();
            var combat = go.AddComponent<PlayerCombat>();
            SetObjectField(combat, "hitboxPrefab", hitboxPrefab.GetComponent<Hitbox>());
            var ranged = go.AddComponent<PlayerRangedAttack>();
            SetObjectField(ranged, "arrowPrefab", arrowPrefab.GetComponent<Projectile>());
            go.AddComponent<PlayerDash>();
            go.AddComponent<PlayerInventory>();
            var bombs = go.AddComponent<PlayerBombs>();
            SetObjectField(bombs, "bombPrefab", bombPrefab.GetComponent<Bomb>());
            go.AddComponent<PlayerDeathSequence>();

            return SaveAsPrefab(go, "Player");
        }

        private static GameObject BuildEnemyPrefab<T>(string name, CharacterFrames frames, float colliderRadius,
            EnemyStats stats, GameObject dropPrefab, float dropChance, GameObject deathFxPrefab,
            Action<T> configure = null, bool knockbackable = true, float invincibility = 0.5f)
            where T : EnemyBase
        {
            var go = new GameObject(name);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = frames.Down[0];
            renderer.sortingOrder = 4;

            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var collider = go.AddComponent<CircleCollider2D>();
            collider.radius = colliderRadius;
            if (knockbackable) go.AddComponent<Knockback>();
            AddSpriteAnimator(go, frames);

            var health = go.AddComponent<Health>();
            SetEnumField(health, "faction", (int)Faction.Enemy);
            SetIntField(health, "maxHealth", stats.maxHealth);
            SetFloatField(health, "invincibilityDuration", invincibility);

            var ai = go.AddComponent<T>();
            SetObjectField(ai, "stats", stats);
            if (dropPrefab != null) SetObjectField(ai, "dropPrefab", dropPrefab);
            SetFloatField(ai, "dropChance", dropChance);
            if (deathFxPrefab != null) SetObjectField(ai, "deathFxPrefab", deathFxPrefab);
            configure?.Invoke(ai);

            return SaveAsPrefab(go, name);
        }

        private static void AddSpriteAnimator(GameObject go, CharacterFrames frames)
        {
            var animator = go.AddComponent<CharacterSpriteAnimator>();
            animator.downFrames = frames.Down;
            animator.upFrames = frames.Up;
            animator.sideFrames = frames.Side;
        }

        private static void AddCharacterBody(GameObject go, float colliderRadius)
        {
            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var collider = go.AddComponent<CircleCollider2D>();
            collider.radius = colliderRadius;
            go.AddComponent<Knockback>();
        }

        private static GameObject SaveAsPrefab(GameObject go, string name)
        {
            string path = PrefabsFolder + "/" + name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject Spawn(GameObject prefab, Vector3 position)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.position = position;
            return instance;
        }

        // ---------- Data assets (load-or-create keeps GUIDs and references stable) ----------

        private static T LoadOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<T>(), path);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<T>(path);
        }

        private static EnemyStats CreateEnemyStats(string name, Action<EnemyStats> configure)
        {
            var stats = LoadOrCreateAsset<EnemyStats>(DataFolder + "/" + name + ".asset");
            configure(stats);
            EditorUtility.SetDirty(stats);
            return stats;
        }

        private static ItemDefinition CreateItem(string name, ItemType type, int amount)
        {
            var item = LoadOrCreateAsset<ItemDefinition>(DataFolder + "/" + name + ".asset");
            item.type = type;
            item.amount = amount;
            EditorUtility.SetDirty(item);
            return item;
        }

        private static Tile CreateTile(string name, Sprite sprite, Tile.ColliderType colliderType, Color color)
        {
            var tile = LoadOrCreateAsset<Tile>(TilesFolder + "/" + name + ".asset");
            tile.sprite = sprite;
            tile.colliderType = colliderType;
            tile.color = color;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        // ---------- Sprite generation ----------

        private static Sprite MakeSprite(string name, int width, int height, Func<int, int, Color32> pixel)
        {
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = pixel(x, y);
            return MakeSpriteBuffer(name, width, height, pixels);
        }

        private static Sprite MakeSpriteBuffer(string name, int width, int height, Color32[] pixels)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();

            string path = SpritesFolder + "/" + name + ".png";
            File.WriteAllBytes(Absolute(path), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Func<int, int, Color32> Disc(int size, Color32 fill, Color32 outline)
        {
            float center = (size - 1) / 2f;
            float radius = size / 2f - 0.5f;
            return (x, y) =>
            {
                float d = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
                if (d > radius) return Transparent;
                if (d > radius - 1.6f) return outline;
                return fill;
            };
        }

        // ---------- Character sprite generation ----------

        private struct CharacterSpec
        {
            public Color32 Skin, Hair, Tunic, TunicDark, Boots, Eye, CapeColor;
            public bool HasHair, PointyEars, Tusks, Horns, Cape, Strap;
            public bool Visor;       // helmet slit instead of eyes (knights)
            public bool TabardCross; // crusader cross on chest and back
            public int Bulk;         // extra half-width in source pixels (brute/boss heft)
        }

        private struct CharacterFrames
        {
            public Sprite[] Down, Up, Side;
        }

        /// 9 sprites per character: down/up/side, each [idle, walkA, walkB].
        private static CharacterFrames MakeCharacterFrames(string baseName, int size, CharacterSpec spec)
        {
            Sprite[] MakeDirection(int dir, string dirName)
            {
                var frames = new Sprite[3];
                for (int f = 0; f < 3; f++)
                    frames[f] = MakeSpriteBuffer($"{baseName}_{dirName}{f}", size, size,
                        PaintCharacter(size, spec, dir, f));
                return frames;
            }

            return new CharacterFrames
            {
                Down = MakeDirection(0, "Down"),
                Up = MakeDirection(1, "Up"),
                Side = MakeDirection(2, "Side"),
            };
        }

        /// Paints a top-down humanoid. dir: 0 = facing camera, 1 = back, 2 = right
        /// profile (left is flipX at runtime). frame: 0 idle, 1/2 walk (legs swap).
        private static Color32[] PaintCharacter(int size, CharacterSpec spec, int dir, int frame)
        {
            var buf = new Color32[size * size];
            int S(int v) => Mathf.Max(1, v * size / 32);
            void Px(int x, int y, Color32 c)
            {
                if (x >= 0 && x < size && y >= 0 && y < size) buf[y * size + x] = c;
            }
            void Fill(int x0, int y0, int x1, int y1, Color32 c)
            {
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                        Px(x, y, c);
            }
            void Ellipse(float ex, float ey, float rx, float ry, Color32 c, int minY = 0)
            {
                for (int y = Mathf.Max(minY, (int)(ey - ry)); y <= ey + ry; y++)
                    for (int x = (int)(ex - rx); x <= ex + rx; x++)
                    {
                        float nx = (x - ex) / rx, ny = (y - ey) / ry;
                        if (nx * nx + ny * ny <= 1f) Px(x, y, c);
                    }
            }

            int cx = size / 2;
            bool side = dir == 2;
            int halfW = S(6) + spec.Bulk - (side ? S(2) : 0);

            // legs (walk frames lift alternating feet)
            int liftL = frame == 1 ? S(1) : 0;
            int liftR = frame == 2 ? S(1) : 0;
            Fill(cx - S(4), S(3) + liftL, cx - S(4) + S(3) - 1, S(8), spec.Boots);
            Fill(cx + S(1), S(3) + liftR, cx + S(1) + S(3) - 1, S(8), spec.Boots);

            // cape behind the body (back view shows it fully; side view trails it)
            var capeColor = spec.CapeColor.a > 0 ? spec.CapeColor : spec.TunicDark;
            if (spec.Cape && dir == 1)
                Fill(cx - halfW - S(2), S(4), cx + halfW + S(2) - 1, S(16), capeColor);
            if (spec.Cape && side)
                Fill(cx - halfW - S(3), S(4), cx - halfW - S(1), S(15), capeColor);

            // body
            Fill(cx - halfW, S(8), cx + halfW - 1, S(17), spec.Tunic);
            Fill(cx - halfW, S(8), cx + halfW - 1, S(9), spec.TunicDark);   // hem shadow
            Fill(cx - halfW, S(11), cx + halfW - 1, S(11), spec.TunicDark); // belt

            // crusader tabard cross (front and across the back)
            if (spec.TabardCross && !side)
            {
                var cross = new Color32(158, 30, 38, 255);
                Fill(cx - S(1), S(9), cx, S(16), cross);
                Fill(cx - S(4), S(13), cx + S(3), S(14), cross);
            }

            // quiver strap (archer)
            if (spec.Strap && !side)
                for (int y = S(8); y <= S(17); y++)
                {
                    int x = cx - halfW + (y - S(8));
                    Px(x, y, spec.Boots);
                    Px(x + 1, y, spec.Boots);
                }

            // arms
            if (!side)
            {
                Fill(cx - halfW - S(2), S(10), cx - halfW - 1, S(15), spec.Skin);
                Fill(cx + halfW, S(10), cx + halfW + S(2) - 1, S(15), spec.Skin);
            }
            else
            {
                Fill(cx + S(2), S(9), cx + S(3), S(14), spec.Skin); // leading arm
            }

            // head
            float hx = side ? cx + S(1) : cx;
            float hy = S(22);
            float hr = S(7) + spec.Bulk * 0.5f;
            Ellipse(hx, hy, hr, hr, spec.Skin);

            // hair / helm (clipped above the brow so the face stays visible)
            if (spec.HasHair)
            {
                if (dir == 1) Ellipse(hx, hy, hr, hr, spec.Hair);                                 // back of head
                else if (dir == 0) Ellipse(hx, hy, hr, hr, spec.Hair, (int)(hy + S(1)));          // fringe
                else
                {
                    Ellipse(hx, hy, hr, hr, spec.Hair, (int)(hy + S(1)));                          // cap
                    Fill((int)(hx - hr), (int)(hy - hr + S(2)), (int)(hx - hr) + S(2), (int)(hy + hr) - S(1), spec.Hair);
                }
            }

            // pointy ears
            if (spec.PointyEars && dir != 1)
            {
                Fill((int)(hx - hr) - S(2), (int)hy, (int)(hx - hr), (int)hy + S(2), spec.Skin);
                if (!side)
                    Fill((int)(hx + hr), (int)hy, (int)(hx + hr) + S(2), (int)hy + S(2), spec.Skin);
            }

            // horns
            if (spec.Horns)
            {
                var bone = new Color32(226, 218, 196, 255);
                Fill((int)(hx - hr * 0.7f) - S(1), (int)(hy + hr) - S(1), (int)(hx - hr * 0.7f), (int)(hy + hr) + S(2), bone);
                Fill((int)(hx + hr * 0.7f), (int)(hy + hr) - S(1), (int)(hx + hr * 0.7f) + S(1), (int)(hy + hr) + S(2), bone);
            }

            // face
            var tusk = new Color32(240, 236, 220, 255);
            var visorDark = new Color32(22, 22, 30, 255);
            if (dir == 0 && spec.Visor)
            {
                // great-helm slit: dark band with a pale glint running through it
                Fill((int)hx - S(5), (int)hy - S(1), (int)hx + S(5), (int)hy, visorDark);
                Fill((int)hx - S(3), (int)hy - S(1), (int)hx + S(3), (int)hy - S(1), spec.Eye);
            }
            else if (dir == 0)
            {
                Fill((int)hx - S(3), (int)hy - S(1), (int)hx - S(2), (int)hy, spec.Eye);
                Fill((int)hx + S(2), (int)hy - S(1), (int)hx + S(3), (int)hy, spec.Eye);
                if (spec.Tusks)
                {
                    Fill((int)hx - S(4), (int)hy - S(5), (int)hx - S(3), (int)hy - S(3), tusk);
                    Fill((int)hx + S(3), (int)hy - S(5), (int)hx + S(4), (int)hy - S(3), tusk);
                }
            }
            else if (side && spec.Visor)
            {
                Fill((int)hx, (int)hy - S(1), (int)(hx + hr) - S(1), (int)hy, visorDark);
                Fill((int)hx + S(2), (int)hy - S(1), (int)hx + S(4), (int)hy - S(1), spec.Eye);
            }
            else if (side)
            {
                Fill((int)hx + S(2), (int)hy - S(1), (int)hx + S(3), (int)hy, spec.Eye);
                if (spec.Tusks)
                    Fill((int)(hx + hr) - S(1), (int)hy - S(5), (int)(hx + hr), (int)hy - S(3), tusk);
            }

            OutlineBuffer(buf, size, size);
            return buf;
        }

        /// 1px dark outline around the silhouette so characters read against the floor.
        private static void OutlineBuffer(Color32[] buf, int width, int height)
        {
            var outline = new Color32(30, 26, 34, 255);
            var src = (Color32[])buf.Clone();
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                if (src[y * width + x].a != 0) continue;
                bool edge = (x > 0 && src[y * width + x - 1].a != 0)
                            || (x < width - 1 && src[y * width + x + 1].a != 0)
                            || (y > 0 && src[(y - 1) * width + x].a != 0)
                            || (y < height - 1 && src[(y + 1) * width + x].a != 0);
                if (edge) buf[y * width + x] = outline;
            }
        }

        private static Func<int, int, Color32> HeartShape(int size, Color32 fill)
        {
            // Classic implicit heart: (x² + y² − 1)³ − x²y³ ≤ 0
            return (x, y) =>
            {
                float nx = (x + 0.5f) / size * 2.6f - 1.3f;
                float ny = (y + 0.5f) / size * 2.6f - 1.4f;
                float v = nx * nx + ny * ny - 1f;
                return v * v * v - nx * nx * ny * ny * ny <= 0f ? fill : Transparent;
            };
        }

        private static Func<int, int, Color32> SlashShape(int width, int height)
        {
            float cy = (height - 1) / 2f;
            float x0 = 5f, x1 = width - 6f;
            return (x, y) =>
            {
                float px = Mathf.Clamp(x, x0, x1);
                float d = Mathf.Sqrt((x - px) * (x - px) + (y - cy) * (y - cy));
                if (d < 4f) return new Color32(255, 255, 255, 235);
                if (d < 6f) return new Color32(255, 255, 255, 110);
                return Transparent;
            };
        }

        private static Func<int, int, Color32> ArrowShape(int width, int height)
        {
            var shaft = new Color32(225, 205, 140, 255);
            var head = new Color32(250, 245, 210, 255);
            float midY = (height - 1) / 2f;
            return (x, y) =>
            {
                if (x < width - 5)
                    return Mathf.Abs(y - midY) <= 0.6f && x >= 1 ? shaft : Transparent;
                float spread = (width - 1 - x) * 0.6f + 0.4f;
                return Mathf.Abs(y - midY) <= spread ? head : Transparent;
            };
        }

        private static Func<int, int, Color32> KeyShape()
        {
            var gold = new Color32(235, 190, 70, 255);
            return (x, y) =>
            {
                float dx = x - 4.5f, dy = y - 8f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d <= 3.4f) return d >= 1.7f ? gold : Transparent; // bow ring with a hole
                bool stem = y >= 7 && y <= 8 && x >= 7 && x <= 14;
                bool tooth1 = x >= 11 && x <= 12 && y >= 4 && y <= 6;
                bool tooth2 = x >= 14 && x <= 15 && y >= 4 && y <= 6;
                return stem || tooth1 || tooth2 ? gold : Transparent;
            };
        }

        private static Func<int, int, Color32> DoorShape(int size)
        {
            var frame = new Color32(45, 38, 32, 255);
            var slab = new Color32(82, 70, 58, 255);
            var plank = new Color32(120, 102, 82, 255);
            return (x, y) =>
            {
                if (x < 3 || x >= size - 3 || y < 3 || y >= size - 3) return frame;
                int inner = x % 16;
                return inner >= 3 && inner <= 12 ? plank : slab;
            };
        }

        private static Func<int, int, Color32> StoneFloor()
        {
            var seam = new Color32(105, 102, 110, 255);
            return (x, y) =>
            {
                if (x % 16 == 0 || y % 16 == 0) return seam;
                int slabHash = ((x / 16) * 31 + (y / 16) * 17) & 3;
                int v = 150 + slabHash * 8;
                int h = ((x * 73856093) ^ (y * 19349663)) & 1023;
                if (h < 60) v += 12;
                else if (h > 980) v -= 14;
                return new Color32((byte)v, (byte)v, (byte)Mathf.Min(255, v + 6), 255);
            };
        }

        private static Func<int, int, Color32> MossyFloor()
        {
            var stone = StoneFloor();
            var moss = new Color32(88, 124, 70, 255);
            var mossDark = new Color32(72, 104, 58, 255);
            return (x, y) =>
            {
                float n = Mathf.PerlinNoise(x * 0.18f, y * 0.18f);
                if (x % 16 != 0 && y % 16 != 0 && n > 0.6f)
                    return n > 0.72f ? mossDark : moss;
                return stone(x, y);
            };
        }

        private static Func<int, int, Color32> CarpetPattern()
        {
            var border = new Color32(118, 28, 34, 255);
            var trim = new Color32(190, 150, 60, 255);
            var weave = new Color32(165, 42, 48, 255);
            var weaveAlt = new Color32(152, 38, 44, 255);
            return (x, y) =>
            {
                if (x < 2 || x > 29 || y < 2 || y > 29) return border;
                if (x == 2 || x == 29 || y == 2 || y == 29) return trim;
                return ((x + y) & 3) == 0 ? weaveAlt : weave;
            };
        }

        private static Func<int, int, Color32> FlameOrbPattern()
        {
            var outer = new Color32(255, 140, 45, 255);
            var core = new Color32(255, 228, 130, 255);
            return (x, y) =>
            {
                float dx = (x - 7.5f) / 4f;
                float dy = (y - 6.5f) / 5.5f;
                if (dx * dx + dy * dy > 1f) return Transparent;
                float cx = (x - 7.5f) / 2f;
                float cy = (y - 5.5f) / 3f;
                return cx * cx + cy * cy <= 1f ? core : outer;
            };
        }

        private static Func<int, int, Color32> PlatePattern(bool pressed)
        {
            var face = pressed ? new Color32(78, 76, 90, 255) : new Color32(116, 114, 128, 255);
            var rim = new Color32(54, 52, 66, 255);
            var dot = pressed ? new Color32(255, 200, 90, 255) : new Color32(90, 88, 102, 255);
            return (x, y) =>
            {
                if (x < 2 || x >= 18 || y < 2 || y >= 18) return Transparent;
                if (x < 4 || x >= 16 || y < 4 || y >= 16) return rim;
                bool center = Mathf.Abs(x - 9.5f) <= 1.5f && Mathf.Abs(y - 9.5f) <= 1.5f;
                return center ? dot : face;
            };
        }

        private static Color32[] PaintPushBlock(int size)
        {
            var buf = new Color32[size * size];
            var face = new Color32(132, 128, 144, 255);
            var top = new Color32(158, 154, 170, 255);
            var crack = new Color32(96, 92, 108, 255);
            for (int y = 2; y < size - 2; y++)
            for (int x = 2; x < size - 2; x++)
            {
                var c = y >= size - 9 ? top : face;
                int hash = ((x * 73856093) ^ (y * 19349663)) & 1023;
                if (hash < 40) c = crack;
                buf[y * size + x] = c;
            }
            OutlineBuffer(buf, size, size);
            return buf;
        }

        private static Func<int, int, Color32> SwitchPattern(bool pressed)
        {
            var ring = pressed ? new Color32(255, 200, 90, 255) : new Color32(150, 130, 70, 255);
            var center = pressed ? new Color32(255, 230, 150, 255) : new Color32(70, 66, 80, 255);
            return (x, y) =>
            {
                float d = Mathf.Sqrt((x - 9.5f) * (x - 9.5f) + (y - 9.5f) * (y - 9.5f));
                if (d > 8f) return Transparent;
                if (d > 6f) return ring;
                return center;
            };
        }

        private static Func<int, int, Color32> SpikesUpPattern()
        {
            var steel = new Color32(198, 204, 216, 255);
            var shade = new Color32(122, 128, 142, 255);
            var plate = new Color32(70, 68, 82, 255);
            return (x, y) =>
            {
                if (y >= 2 && y <= 4) return plate;
                if (y > 4 && y <= 14)
                {
                    int spikeCenter = (x / 8) * 8 + 4;
                    float halfWidth = (14 - y) * 0.32f;
                    if (Mathf.Abs(x - spikeCenter) <= halfWidth)
                        return x < spikeCenter ? steel : shade;
                }
                return Transparent;
            };
        }

        private static Func<int, int, Color32> SpikesDownPattern()
        {
            var nub = new Color32(150, 155, 168, 255);
            var plate = new Color32(70, 68, 82, 255);
            return (x, y) =>
            {
                if (y >= 2 && y <= 4) return plate;
                if (y >= 5 && y <= 6)
                {
                    int spikeCenter = (x / 8) * 8 + 4;
                    if (Mathf.Abs(x - spikeCenter) <= 1) return nub;
                }
                return Transparent;
            };
        }

        private static Func<int, int, Color32> WallTopPattern()
        {
            var slab = new Color32(58, 56, 70, 255);
            var border = new Color32(38, 36, 48, 255);
            var light = new Color32(66, 64, 79, 255);
            var dark = new Color32(50, 48, 62, 255);
            return (x, y) =>
            {
                if (x < 2 || x >= 30 || y < 2 || y >= 30) return border;
                int hash = ((x * 73856093) ^ (y * 19349663)) & 1023;
                if (hash < 60) return light;
                if (hash > 980) return dark;
                return slab;
            };
        }

        private static Func<int, int, Color32> BrickPattern()
        {
            var brick = new Color32(95, 92, 105, 255);
            var brickAlt = new Color32(84, 82, 96, 255);
            var highlight = new Color32(112, 108, 122, 255);
            var mortar = new Color32(52, 50, 62, 255);
            return (x, y) =>
            {
                bool mortarRow = y % 16 == 0 || y % 16 == 15;
                int row = y / 16;
                int seamX = row % 2 == 0 ? 0 : 8;
                bool mortarCol = (x + seamX) % 16 == 0;
                if (mortarRow || mortarCol) return mortar;
                if (y % 16 >= 12) return highlight;
                return ((x / 8) + (y / 8)) % 2 == 0 ? brick : brickAlt;
            };
        }

        private static Func<int, int, Color32> CrackDecor()
        {
            var dark = new Color32(38, 35, 45, 190);
            return (x, y) =>
            {
                float cy = 16f + 7f * Mathf.Sin(x * 0.45f) + 3.5f * Mathf.Sin(x * 1.1f + 2f);
                if (Mathf.Abs(y - cy) <= 0.9f) return dark;
                if (x >= 18 && x <= 26 && Mathf.Abs(y - (10f + (x - 18) * 1.1f)) <= 0.7f) return dark;
                return Transparent;
            };
        }

        private static Func<int, int, Color32> RubbleDecor()
        {
            var fill = new Color32(118, 115, 125, 255);
            var rim = new Color32(88, 86, 96, 255);
            var pebbles = new[]
            {
                (x: 7f, y: 8f, r: 2.2f), (x: 12f, y: 6f, r: 1.5f), (x: 20f, y: 22f, r: 2.6f),
                (x: 25f, y: 9f, r: 1.8f), (x: 10f, y: 24f, r: 1.9f), (x: 22f, y: 15f, r: 1.4f),
            };
            return (x, y) =>
            {
                foreach (var p in pebbles)
                {
                    float d = Mathf.Sqrt((x - p.x) * (x - p.x) + (y - p.y) * (y - p.y));
                    if (d <= p.r) return d > p.r - 0.9f ? rim : fill;
                }
                return Transparent;
            };
        }

        private static Func<int, int, Color32> BonesDecor()
        {
            var bone = new Color32(228, 222, 205, 255);
            var socket = new Color32(40, 38, 45, 255);
            return (x, y) =>
            {
                // long bone with knobbed ends
                bool shaft = y >= 8 && y <= 10 && x >= 7 && x <= 18;
                bool knobA = (x - 6) * (x - 6) + (y - 9) * (y - 9) <= 4;
                bool knobB = (x - 19) * (x - 19) + (y - 9) * (y - 9) <= 4;
                // small diagonal bone
                bool diag = x >= 20 && x <= 27 && Mathf.Abs(y - (x - 14)) <= 1f;
                // skull
                float sd = Mathf.Sqrt((x - 9f) * (x - 9f) + (y - 22f) * (y - 22f));
                if (sd <= 3.6f)
                {
                    bool eye = (Mathf.Abs(x - 7.5f) <= 0.7f || Mathf.Abs(x - 10.5f) <= 0.7f) && Mathf.Abs(y - 21.5f) <= 0.8f;
                    return eye ? socket : bone;
                }
                return shaft || knobA || knobB || diag ? bone : Transparent;
            };
        }

        private static Func<int, int, Color32> TorchSprite()
        {
            var wood = new Color32(110, 72, 40, 255);
            var bracket = new Color32(70, 70, 80, 255);
            var flameOuter = new Color32(255, 150, 45, 255);
            var flameInner = new Color32(255, 225, 130, 255);
            return (x, y) =>
            {
                if (y >= 2 && y <= 6 && (x == 7 || x == 8)) return wood;
                if (y >= 7 && y <= 8 && x >= 6 && x <= 9) return bracket;
                if (y >= 8 && y <= 14)
                {
                    float halfWidth = 3.2f - (y - 8) * 0.45f;
                    float dx = Mathf.Abs(x - 7.5f);
                    if (dx <= halfWidth * 0.5f && y <= 12) return flameInner;
                    if (dx <= halfWidth) return flameOuter;
                }
                return Transparent;
            };
        }

        // ---------- Prop sprites ----------

        private static Color32[] PaintPot(int size)
        {
            var buf = new Color32[size * size];
            var clay = new Color32(188, 110, 68, 255);
            var clayLight = new Color32(214, 142, 94, 255);
            var rim = new Color32(148, 82, 46, 255);
            var mouth = new Color32(84, 46, 26, 255);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = (x - 7.5f) / 5.4f, ny = (y - 5.5f) / 4.6f;
                if (nx * nx + ny * ny <= 1f)
                    buf[y * size + x] = nx > -0.75f && nx < -0.3f && ny < 0.3f ? clayLight : clay;
            }
            for (int x = 4; x <= 11; x++)
            {
                buf[9 * size + x] = rim;
                buf[10 * size + x] = rim;
            }
            for (int x = 5; x <= 10; x++) buf[10 * size + x] = mouth;
            OutlineBuffer(buf, size, size);
            return buf;
        }

        private static Color32[] PaintBoots(int size)
        {
            var buf = new Color32[size * size];
            var leather = new Color32(140, 92, 48, 255);
            var sole = new Color32(84, 56, 28, 255);
            var buckle = new Color32(220, 190, 90, 255);
            void Fill(int x0, int y0, int x1, int y1, Color32 c)
            {
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                        if (x >= 0 && x < size && y >= 0 && y < size)
                            buf[y * size + x] = c;
            }
            Fill(3, 6, 6, 12, leather);   // left shaft
            Fill(3, 4, 8, 6, leather);    // left foot
            Fill(3, 3, 8, 3, sole);
            Fill(9, 6, 12, 12, leather);  // right shaft
            Fill(9, 4, 14, 6, leather);   // right foot
            Fill(9, 3, 14, 3, sole);
            buf[9 * size + 5] = buckle;
            buf[9 * size + 11] = buckle;
            OutlineBuffer(buf, size, size);
            return buf;
        }

        private static Color32[] PaintPedestal(int size)
        {
            var buf = new Color32[size * size];
            var dark = new Color32(96, 94, 108, 255);
            var light = new Color32(134, 132, 148, 255);
            void Slab(float cy, Color32 c)
            {
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - 11.5f) / 10f, ny = (y - cy) / 4.6f;
                    if (nx * nx + ny * ny <= 1f) buf[y * size + x] = c;
                }
            }
            Slab(6f, dark);
            Slab(8.5f, light);
            OutlineBuffer(buf, size, size);
            return buf;
        }

        // ---------- Props & shop ----------

        private static GameObject BuildPotPrefab(Sprite potSprite, GameObject coinDrop, GameObject heartDrop, GameObject breakFx)
        {
            var go = new GameObject("Pot");
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = potSprite;
            renderer.sortingOrder = 3;
            var collider = go.AddComponent<CircleCollider2D>();
            collider.radius = 0.28f;
            var breakable = go.AddComponent<Breakable>();
            breakable.coinDropPrefab = coinDrop;
            breakable.coinChance = 0.55f; // generous enough to afford the full shop
            breakable.heartDropPrefab = heartDrop;
            breakable.breakFxPrefab = breakFx;
            return SaveAsPrefab(go, "Pot");
        }

        private static GameObject BuildPuffPrefab(string name, Sprite sprite, Color tint,
            float lifetime, float startScale, float endScale)
        {
            var go = new GameObject(name);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = tint;
            renderer.sortingOrder = 8;
            var fx = go.AddComponent<ExplosionFx>();
            SetFloatField(fx, "lifetime", lifetime);
            SetFloatField(fx, "startScale", startScale);
            SetFloatField(fx, "endScale", endScale);
            return SaveAsPrefab(go, name);
        }

        private static void CreateShopPedestal(Sprite baseSprite, Sprite itemSprite, Vector2 position,
            ShopItemType type, int price, string displayName, bool oneTime = true)
        {
            var go = new GameObject("Shop_" + type);
            go.transform.position = new Vector3(position.x, position.y, 0f);
            var baseRenderer = go.AddComponent<SpriteRenderer>();
            baseRenderer.sprite = baseSprite;
            baseRenderer.sortingOrder = 2;
            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.55f;
            var pedestal = go.AddComponent<ShopPedestal>();
            pedestal.itemType = type;
            pedestal.price = price;
            pedestal.displayName = displayName;
            pedestal.oneTime = oneTime;

            var item = new GameObject("Item");
            item.transform.SetParent(go.transform, false);
            item.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            item.transform.localScale = Vector3.one * 1.3f;
            var itemRenderer = item.AddComponent<SpriteRenderer>();
            itemRenderer.sprite = itemSprite;
            itemRenderer.sortingOrder = 3;

            var label = new GameObject("Price");
            label.transform.SetParent(go.transform, false);
            label.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            var text = label.AddComponent<TextMesh>();
            text.text = price.ToString();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 48;
            text.characterSize = 0.045f;
            text.anchor = TextAnchor.MiddleCenter;
            text.color = new Color(1f, 0.85f, 0.4f);
            var labelRenderer = label.GetComponent<MeshRenderer>();
            labelRenderer.sharedMaterial = text.font.material;
            labelRenderer.sortingOrder = 6;
            pedestal.priceLabel = text; // affordability tinting at runtime
        }

        private static void CreateCrackedWall(DungeonMaps maps, Tile gapFloor, Sprite sprite, Vector2Int gapOrigin)
        {
            // Carve the passage like a door, then plug it with the bombable wall.
            for (int dx = 0; dx < 2; dx++)
            for (int dy = 0; dy < 2; dy++)
            {
                var cell = new Vector3Int(gapOrigin.x + dx, gapOrigin.y + dy, 0);
                maps.Walls.SetTile(cell, null);
                maps.Ground.SetTile(cell, gapFloor);
            }

            var go = new GameObject("CrackedWall");
            go.transform.position = new Vector3(gapOrigin.x + 1f, gapOrigin.y + 1f, 0f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 2;
            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(2.05f, 2.05f);
            go.AddComponent<CrackedWall>();
        }

        private static void CreateGearPedestal(Sprite baseSprite, Sprite itemSprite, Vector2 position,
            GearType type, string displayName)
        {
            var go = new GameObject("Gear_" + type);
            go.transform.position = new Vector3(position.x, position.y, 0f);
            var baseRenderer = go.AddComponent<SpriteRenderer>();
            baseRenderer.sprite = baseSprite;
            baseRenderer.sortingOrder = 2;
            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.5f;
            var gear = go.AddComponent<GearPickup>();
            gear.gearType = type;
            gear.displayName = displayName;

            var item = new GameObject("Item");
            item.transform.SetParent(go.transform, false);
            item.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            item.transform.localScale = Vector3.one * 1.3f;
            var itemRenderer = item.AddComponent<SpriteRenderer>();
            itemRenderer.sprite = itemSprite;
            itemRenderer.sortingOrder = 3;
        }

        private static GameObject BuildExplosionFxPrefab(Sprite sprite)
        {
            var go = new GameObject("ExplosionFx");
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 9;
            go.AddComponent<ExplosionFx>();
            return SaveAsPrefab(go, "ExplosionFx");
        }

        private static GameObject BuildBombPrefab(Sprite sprite, GameObject explosionFxPrefab)
        {
            var go = new GameObject("Bomb");
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 4;
            var bomb = go.AddComponent<Bomb>();
            bomb.explosionFxPrefab = explosionFxPrefab;
            return SaveAsPrefab(go, "Bomb");
        }

        private static Color32[] PaintBomb(int size)
        {
            var buf = new Color32[size * size];
            var body = new Color32(45, 45, 56, 255);
            var shine = new Color32(95, 95, 112, 255);
            var fuse = new Color32(122, 82, 42, 255);
            var spark = new Color32(255, 205, 80, 255);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - 7.5f, dy = y - 6.5f;
                if (dx * dx + dy * dy <= 27f)
                    buf[y * size + x] = (x - 6) * (x - 6) + (y - 9) * (y - 9) <= 2f ? shine : body;
            }
            buf[12 * size + 10] = fuse;
            buf[13 * size + 11] = fuse;
            buf[14 * size + 12] = spark;
            OutlineBuffer(buf, size, size);
            return buf;
        }

        private static Color32[] PaintSword(int size)
        {
            var buf = new Color32[size * size];
            var blade = new Color32(212, 218, 234, 255);
            var edge = new Color32(240, 244, 252, 255);
            var gold = new Color32(222, 182, 72, 255);
            var grip = new Color32(112, 72, 40, 255);
            void Fill(int x0, int y0, int x1, int y1, Color32 c)
            {
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                        if (x >= 0 && x < size && y >= 0 && y < size)
                            buf[y * size + x] = c;
            }
            Fill(7, 5, 8, 13, blade);
            Fill(7, 5, 7, 13, edge);   // edge highlight
            Fill(7, 14, 8, 14, blade); // tip
            Fill(4, 3, 11, 4, gold);   // crossguard
            Fill(7, 1, 8, 2, grip);
            Fill(7, 0, 8, 0, gold);    // pommel
            OutlineBuffer(buf, size, size);
            return buf;
        }

        private static Color32[] PaintBow(int size)
        {
            var buf = new Color32[size * size];
            var wood = new Color32(168, 116, 52, 255);
            var stringColor = new Color32(228, 228, 234, 255);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - 4f) * (x - 4f) + (y - 8f) * (y - 8f));
                if (x >= 4 && Mathf.Abs(d - 6.2f) <= 0.9f)
                    buf[y * size + x] = wood;
            }
            for (int y = 2; y <= 14; y++)
                buf[y * size + 4] = stringColor;
            OutlineBuffer(buf, size, size);
            return buf;
        }

        private static Func<int, int, Color32> PuffShape(int size)
        {
            float center = (size - 1) / 2f;
            return (x, y) =>
            {
                float d = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center)) / (size / 2f);
                if (d >= 1f) return Transparent;
                if (d < 0.4f) return new Color32(238, 238, 244, 235);
                return new Color32(205, 205, 215, (byte)(190 * (1f - d)));
            };
        }

        private static Func<int, int, Color32> ExplosionShape(int size)
        {
            float center = (size - 1) / 2f;
            return (x, y) =>
            {
                float d = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center)) / (size / 2f);
                if (d >= 1f) return Transparent;
                if (d < 0.3f) return new Color32(255, 250, 220, 255);
                byte alpha = (byte)(235 * (1f - d));
                return d < 0.62f
                    ? new Color32(255, 170, 70, alpha)
                    : new Color32(255, 110, 40, alpha);
            };
        }

        private static Func<int, int, Color32> CrackedWallShape()
        {
            var brick = BrickPattern();
            var crack = new Color32(28, 26, 34, 255);
            return (x, y) =>
            {
                float mainCrackX = 32f + 9f * Mathf.Sin(y * 0.22f) + 4f * Mathf.Sin(y * 0.61f + 1.7f);
                if (Mathf.Abs(x - mainCrackX) <= 1.4f) return crack;
                if (x > 20 && x < 44 && Mathf.Abs(y - (32f + (x - 32f) * 0.8f)) <= 1.2f) return crack;
                return brick(x, y);
            };
        }

        // ---------- SFX synthesis (chiptune waves rendered to WAV) ----------

        private static float Sq(float t, float f) => Mathf.Sign(Mathf.Sin(2f * Mathf.PI * f * t));
        private static float SawW(float t, float f) => (t * f - Mathf.Floor(t * f)) * 2f - 1f;
        private static float Tri(float t, float f) => Mathf.PingPong(t * f * 2f, 1f) * 2f - 1f;

        private static float NoiseW(float t)
        {
            float v = Mathf.Sin(t * 91234.5f) * 43758.547f;
            return (v - Mathf.Floor(v)) * 2f - 1f;
        }

        /// Note arpeggio; wave: 0 = square, 1 = sine, 2 = triangle.
        private static Func<float, float> Chiptune(float noteLength, int wave, params float[] notes) => t =>
        {
            int i = Mathf.Min((int)(t / noteLength), notes.Length - 1);
            float localT = t - i * noteLength;
            float f = notes[i];
            float w = wave == 1 ? Mathf.Sin(2f * Mathf.PI * f * t) : wave == 2 ? Tri(t, f) : Sq(t, f);
            return w * Mathf.Exp(-5f * localT / noteLength);
        };

        /// Step sequencer: walks `notes` (0 = rest) at fixed step length with a soft
        /// per-note envelope. Wave phase uses absolute time, so repeated notes don't click.
        /// wave: 0 = square, 1 = sine, 2 = triangle.
        private static Func<float, float> Sequence(float stepLength, int wave, float attack,
            float decayRate, float gain, params float[] notes)
        {
            return t =>
            {
                int step = (int)(t / stepLength);
                float f = notes[step % notes.Length];
                if (f <= 0f) return 0f;
                float localT = t - step * stepLength;
                float w = wave == 1 ? Mathf.Sin(2f * Mathf.PI * f * t) : wave == 2 ? Tri(t, f) : Sq(t, f);
                float envelope = Mathf.Min(1f, localT / attack) * Mathf.Exp(-localT * decayRate);
                return w * envelope * gain;
            };
        }

        /// 24s ambient bed in A minor: drone + breathing fifth + sparse melody + wind.
        private static Func<float, float> DungeonMusic()
        {
            var melody = Sequence(1.5f, 2, 0.12f, 2.5f, 0.13f,
                220f, 0f, 0f, 261.63f, 0f, 220f, 0f, 0f,
                329.63f, 0f, 293.66f, 261.63f, 0f, 246.94f, 0f, 0f);
            return t =>
            {
                float drone = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.20f
                              + Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.07f;
                float fifth = Mathf.Sin(2f * Mathf.PI * 82.5f * t) * 0.09f;
                float swell = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * t / 12f);
                float wind = NoiseW(t) * 0.025f * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * t / 8f));
                return (drone + fifth) * swell + melody(t) + wind;
            };
        }

        /// 16s boss bed at 120 BPM: eighth-note bass ostinato, kick/snare, lead riff.
        private static Func<float, float> BossMusic()
        {
            var bass = Sequence(0.25f, 0, 0.01f, 9f, 0.16f,
                110f, 110f, 220f, 110f, 110f, 130.81f, 110f, 98f);
            var lead = Sequence(1f, 0, 0.03f, 3.5f, 0.10f,
                440f, 0f, 392f, 440f, 0f, 523.25f, 493.88f, 440f,
                392f, 0f, 329.63f, 392f, 440f, 0f, 0f, 0f);
            return t =>
            {
                float kickT = t % 1f;
                float kick = kickT < 0.3f
                    ? Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(120f, 40f, kickT * 4f) * kickT) * Mathf.Exp(-kickT * 18f) * 0.3f
                    : 0f;
                float snareT = (t + 0.5f) % 1f;
                float snare = snareT < 0.15f ? NoiseW(t) * Mathf.Exp(-snareT * 30f) * 0.18f : 0f;
                return bass(t) + lead(t) + kick + snare;
            };
        }

        private static AudioClip MakeSfx(string name, float duration, Func<float, float> wave)
        {
            const int rate = 22050;
            int count = Mathf.CeilToInt(duration * rate);
            var bytes = new byte[44 + count * 2];
            void Ascii(int offset, string s)
            {
                for (int i = 0; i < s.Length; i++) bytes[offset + i] = (byte)s[i];
            }
            void Int32At(int offset, int v)
            {
                bytes[offset] = (byte)v;
                bytes[offset + 1] = (byte)(v >> 8);
                bytes[offset + 2] = (byte)(v >> 16);
                bytes[offset + 3] = (byte)(v >> 24);
            }
            void Int16At(int offset, short v)
            {
                bytes[offset] = (byte)v;
                bytes[offset + 1] = (byte)(v >> 8);
            }

            Ascii(0, "RIFF"); Int32At(4, 36 + count * 2); Ascii(8, "WAVE");
            Ascii(12, "fmt "); Int32At(16, 16); Int16At(20, 1); Int16At(22, 1);
            Int32At(24, rate); Int32At(28, rate * 2); Int16At(32, 2); Int16At(34, 16);
            Ascii(36, "data"); Int32At(40, count * 2);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / rate;
                Int16At(44 + i * 2, (short)(Mathf.Clamp(wave(t), -1f, 1f) * short.MaxValue * 0.6f));
            }

            string path = AudioFolder + "/" + name + ".wav";
            File.WriteAllBytes(Absolute(path), bytes);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        // ---------- Serialized field helpers (set private [SerializeField] fields) ----------

        private static SerializedProperty FindFieldOrThrow(Component component, string fieldName)
        {
            var so = new SerializedObject(component);
            var prop = so.FindProperty(fieldName);
            if (prop == null)
                throw new InvalidOperationException(
                    $"Field '{fieldName}' not found on {component.GetType().Name} — bootstrap out of sync with scripts.");
            return prop;
        }

        private static void SetObjectField(Component component, string fieldName, Object value)
        {
            // A destroyed/unloaded object is non-null in C# but falsy to Unity, and
            // would silently serialize as a null reference. Fail the build instead.
            if (!ReferenceEquals(value, null) && !value)
                throw new InvalidOperationException(
                    $"Assigning destroyed/unloaded object to '{fieldName}' on {component.GetType().Name}.");

            var prop = FindFieldOrThrow(component, fieldName);
            prop.objectReferenceValue = value;
            prop.serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetIntField(Component component, string fieldName, int value)
        {
            var prop = FindFieldOrThrow(component, fieldName);
            prop.intValue = value;
            prop.serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloatField(Component component, string fieldName, float value)
        {
            var prop = FindFieldOrThrow(component, fieldName);
            prop.floatValue = value;
            prop.serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetEnumField(Component component, string fieldName, int enumIndex)
        {
            var prop = FindFieldOrThrow(component, fieldName);
            prop.enumValueIndex = enumIndex;
            prop.serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- Filesystem ----------

        private static void EnsureFolders()
        {
            foreach (var folder in new[] { SpritesFolder, TilesFolder, PrefabsFolder, ScenesFolder, DataFolder, AnimationsFolder, AudioFolder, ArtFolder })
                Directory.CreateDirectory(Absolute(folder));
            AssetDatabase.Refresh();
        }

        private static string Absolute(string assetPath) =>
            Path.Combine(Path.GetDirectoryName(Application.dataPath), assetPath);
    }
}
