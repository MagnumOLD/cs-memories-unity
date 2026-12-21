using CounterStrikeMemories.Combat;
using CounterStrikeMemories.Match;
using UnityEngine;

namespace CounterStrikeMemories.Presentation
{
    /// <summary>
    /// Lightweight classic HUD renderer. Uses the original imported GoldSrc sprites
    /// directly and deliberately avoids a per-frame Canvas hierarchy.
    /// Attach to the local player object.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CSMClassicHud : MonoBehaviour
    {
        [SerializeField] private CSMMatchPlayer player;
        [SerializeField] private CSMMatchManager match;
        [SerializeField] private CSMClassicHudSpriteLibrary spriteLibrary;

        private int health;
        private int armor;
        private bool helmet;
        private bool hasBomb;
        private bool inBuyZone;
        private int money;
        private int magazine;
        private int reserve;
        private string weaponId;
        private int roundSeconds;
        private int terroristScore;
        private int counterTerroristScore;
        private CSMRoundState roundState;
        private bool hasPlayer;
        private bool hasWeapon;
        private bool missingLibraryWarning;

        private const float ReferenceHeight = 480f;
        private const float DigitWidth = 20f;
        private const float DigitHeight = 25f;

        private void Awake()
        {
            ResolveReferences();
            if (spriteLibrary == null)
                spriteLibrary = Resources.Load<CSMClassicHudSpriteLibrary>("ClassicHUD/CSMClassicHudSpriteLibrary");
            RefreshSnapshot();
        }

        private void Update()
        {
            RefreshSnapshot();
        }

        public void SetTargets(CSMMatchPlayer targetPlayer, CSMMatchManager targetMatch,
            CSMClassicHudSpriteLibrary library = null)
        {
            player = targetPlayer;
            match = targetMatch;
            if (library != null)
                spriteLibrary = library;
            ResolveReferences();
            RefreshSnapshot();
        }

        private void ResolveReferences()
        {
            if (player == null)
                player = GetComponent<CSMMatchPlayer>();
            if (player == null)
                player = FindFirstObjectByType<CSMMatchPlayer>();
            if (match == null)
                match = FindFirstObjectByType<CSMMatchManager>();
        }

        private void RefreshSnapshot()
        {
            if (player == null)
                ResolveReferences();

            hasPlayer = player != null;
            health = hasPlayer && player.Health != null ? Mathf.CeilToInt(player.Health.Health) : 0;
            armor = hasPlayer && player.Health != null ? Mathf.CeilToInt(player.Health.Armor) : 0;
            helmet = hasPlayer && player.Health != null && player.Health.HasHelmet;
            money = hasPlayer ? player.Money : 0;
            hasBomb = hasPlayer && player.HasBomb;
            inBuyZone = hasPlayer && match != null && match.CanBuy(player);

            CSMWeaponController weapons = hasPlayer ? player.Weapons : null;
            hasWeapon = weapons != null && weapons.ActiveWeaponDefinition != null;
            weaponId = hasWeapon ? weapons.ActiveWeaponId : string.Empty;
            magazine = hasWeapon ? weapons.MagazineAmmo : 0;
            reserve = hasWeapon ? weapons.ReserveAmmo : 0;

            if (match != null)
            {
                roundSeconds = Mathf.CeilToInt(match.RemainingTime);
                terroristScore = match.TerroristScore;
                counterTerroristScore = match.CounterTerroristScore;
                roundState = match.State;
            }
            else
            {
                roundSeconds = 0;
                terroristScore = 0;
                counterTerroristScore = 0;
                roundState = CSMRoundState.Waiting;
            }
        }

        private void OnGUI()
        {
            if (spriteLibrary == null)
            {
                if (!missingLibraryWarning)
                {
                    Debug.LogWarning("Classic HUD sprite library is missing. Run Counter-Strike Memories > Import Classic HUD Sprites.", this);
                    missingLibraryWarning = true;
                }
                return;
            }

            float scale = Screen.height / ReferenceHeight;
            float virtualWidth = Screen.width / scale;
            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            GUI.color = Color.white;

            DrawMatchHeader(virtualWidth);
            DrawPlayerStatus();
            DrawWeaponStatus(virtualWidth);

            GUI.color = previousColor;
            GUI.matrix = previousMatrix;
        }

        private void DrawMatchHeader(float width)
        {
            const float top = 12f;
            DrawSprite("stopwatch", width * 0.5f - 76f, top, 24f, 24f);
            int minutes = roundSeconds / 60;
            int seconds = roundSeconds % 60;
            DrawNumber(minutes, width * 0.5f - 44f, top, 2, false);
            DrawNumber(seconds, width * 0.5f + 4f, top, 2, true);

            DrawNumber(terroristScore, width * 0.5f - 104f, top + 2f, 1, false);
            DrawNumber(counterTerroristScore, width * 0.5f + 80f, top + 2f, 1, false);

            if (roundState == CSMRoundState.RoundOver || roundState == CSMRoundState.MatchOver)
                DrawSprite("smallskull", width * 0.5f - 12f, top + 31f, 12f, 12f);
        }

        private void DrawPlayerStatus()
        {
            const float y = ReferenceHeight - 39f;
            DrawSprite("cross", 14f, y - 2f, 24f, 24f);
            DrawNumber(health, 44f, y, 3, false);

            DrawSprite(helmet ? "suithelmet_full" : "suit_full", 146f, y - 2f, 24f, 24f);
            DrawNumber(armor, 176f, y, 3, false);

            DrawSprite("dollar", 14f, 15f, 18f, 25f);
            DrawNumber(money, 38f, 15f, 5, false);
            if (hasBomb)
                DrawSprite("smallc4", 16f, 44f, 12f, 12f);
            if (inBuyZone)
                DrawSprite("buyzone", 42f, 42f, 20f, 20f);
        }

        private void DrawWeaponStatus(float width)
        {
            float right = width - 14f;
            if (!hasWeapon)
                return;

            string iconId = WeaponIconId(weaponId);
            if (!string.IsNullOrEmpty(iconId))
                DrawSprite(iconId, right - 112f, ReferenceHeight - 68f, 48f, 16f);

            DrawNumber(magazine, right - 58f, ReferenceHeight - 39f, 2, false);
            DrawSprite("minus", right - 13f, ReferenceHeight - 39f, 13f, 23f);
            DrawNumber(reserve, right + 2f, ReferenceHeight - 39f, 3, false);
        }

        private static string WeaponIconId(string id)
        {
            if (string.IsNullOrEmpty(id))
                return string.Empty;
            switch (id.ToLowerInvariant())
            {
                case "ak47": case "weapon_ak47": return "d_ak47";
                case "awp": case "weapon_awp": return "d_awp";
                case "deagle": case "weapon_deagle": return "d_deagle";
                case "knife": case "weapon_knife": return "d_knife";
                case "m4a1": case "weapon_m4a1": return "d_m4a1";
                case "mp5navy": case "weapon_mp5navy": return "d_mp5navy";
                case "glock18": case "weapon_glock18": return "d_glock18";
                case "usp": case "weapon_usp": return "d_usp";
                case "p228": case "weapon_p228": return "d_p228";
                case "famas": case "weapon_famas": return "d_famas";
                case "galil": case "weapon_galil": return "d_galil";
                case "aug": case "weapon_aug": return "d_aug";
                case "sg552": case "weapon_sg552": return "d_sg552";
                case "scout": case "weapon_scout": return "d_scout";
                case "g3sg1": case "weapon_g3sg1": return "d_g3sg1";
                case "sg550": case "weapon_sg550": return "d_sg550";
                case "m249": case "weapon_m249": return "d_m249";
                case "m3": case "weapon_m3": return "d_m3";
                case "xm1014": case "weapon_xm1014": return "d_xm1014";
                case "p90": case "weapon_p90": return "d_p90";
                case "ump45": case "weapon_ump45": return "d_ump45";
                case "mac10": case "weapon_mac10": return "d_mac10";
                case "tmp": case "weapon_tmp": return "d_tmp";
                case "elite": case "weapon_elite": return "d_elite";
                case "fiveseven": case "weapon_fiveseven": return "d_fiveseven";
                default: return string.Empty;
            }
        }

        private void DrawNumber(int value, float x, float y, int minimumDigits, bool leadingZeroes)
        {
            string digits = Mathf.Max(0, value).ToString();
            if (leadingZeroes && digits.Length < minimumDigits)
                digits = digits.PadLeft(minimumDigits, '0');

            float cursor = x;
            for (int i = 0; i < digits.Length; i++)
            {
                DrawSprite("number_" + digits[i], cursor, y, DigitWidth, DigitHeight);
                cursor += DigitWidth + 1f;
            }
        }

        private void DrawSprite(string id, float x, float y, float width, float height)
        {
            Sprite sprite = spriteLibrary.Find(id);
            if (sprite == null || sprite.texture == null)
                return;

            Rect source = sprite.rect;
            Texture texture = sprite.texture;
            Rect uv = new Rect(
                source.x / texture.width,
                source.y / texture.height,
                source.width / texture.width,
                source.height / texture.height);
            GUI.DrawTextureWithTexCoords(new Rect(x, y, width, height), texture, uv, true);
        }
    }
}
