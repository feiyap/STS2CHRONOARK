using ChronoArk.Investigators;
using Godot;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Characters;
using STS2RitsuLib.Scaffolding.Godot;
using STS2RitsuLib.Scaffolding.Visuals.StateMachine;

namespace ChronoArk.Characters;

/// <summary>
/// 模组角色「露西」：接入原作露西 Spine（战斗/商店/休息点）与头像资源；
/// 不再携带原版打击与格挡，初始卡组由露西初始抽与各入队调查员按职业带入的基础牌组成。
/// </summary>
[RegisterCharacter]
public sealed class LucyCharacter : ModCharacterTemplate<ChronoArkCardPool, ChronoArkRelicPool, ChronoArkPotionPool>
{
    public static readonly Color ThemeColor = new(0.29f, 0.66f, 0.85f);

    private const string SceneRoot = $"{Entry.ResPath}/scenes/characters";
    private const string UiSceneRoot = $"{Entry.ResPath}/scenes/ui";
    private const string ImageRoot = $"{Entry.ResPath}/images/characters";
    private const string CharacterScenePath = $"{SceneRoot}/lucy_character.tscn";
    private const string EnergyCounterScenePath = $"{UiSceneRoot}/lucy_energy_counter.tscn";
    private const string CharSelectBgScenePath = $"{UiSceneRoot}/lucy_char_select_bg.tscn";
    private const string MerchantScenePath = $"{SceneRoot}/lucy_merchant.tscn";
    private const string RestSiteScenePath = $"{SceneRoot}/lucy_rest_site.tscn";

    public override Color NameColor => ThemeColor;
    public override Color EnergyLabelOutlineColor => new(0.14f, 0.08f, 0.34f);
    public override Color MapDrawingColor => ThemeColor;
    public override CharacterGender Gender => CharacterGender.Feminine;

    public override int StartingHp => 80;
    public override int StartingGold => 99;

    public override CharacterAssetProfile AssetProfile => new(
        Scenes: new CharacterSceneAssetSet(
            VisualsPath: CharacterScenePath,
            EnergyCounterPath: EnergyCounterScenePath,
            MerchantAnimPath: MerchantScenePath,
            RestSiteAnimPath: RestSiteScenePath),
        Ui: new CharacterUiAssetSet(
            IconTexturePath: $"{ImageRoot}/lucy_portrait_icon.png",
            IconOutlineTexturePath: $"{ImageRoot}/lucy_portrait_icon.png",
            IconPath: $"{SceneRoot}/lucy_icon.tscn",
            CharacterSelectBgPath: CharSelectBgScenePath,
            CharacterSelectIconPath: $"{ImageRoot}/lucy_select.png",
            CharacterSelectLockedIconPath: $"{ImageRoot}/lucy_select_locked.png",
            MapMarkerPath: $"{ImageRoot}/lucy_portrait_icon.png"));

    // 未覆盖的资源（如能量表盘、选人背景、多人手势、拖尾等）继续回退原版静默猎手。
    public override string? PlaceholderCharacterId => "silent";
    public override bool RequiresEpochAndTimeline => false;
    public override float AttackAnimDelay => 0f;
    public override float CastAnimDelay => 0f;

    protected override NCreatureVisuals? TryCreateCreatureVisuals()
    {
        return RitsuGodotNodeFactories.CreateFromScenePath<NCreatureVisuals>(CharacterScenePath);
    }

    protected override CreatureAnimator? SetupCustomCreatureAnimator(MegaSprite controller)
    {
        var skinName = ChronoArkDlcHelper.GetEffectiveStarterDraw() switch
        {
            LucyStarterDrawKind.Snap => "Swim_Skin",
            LucyStarterDrawKind.Showdown => "Casino_Skin",
            _ => "skin_1"
        };

        try
        {
            var skeleton = controller.GetSkeleton();
            if (skeleton != null)
            {
                skeleton.SetSkinByName(skinName);
                skeleton.SetSlotsToSetupPose();
            }
        }
        catch (Exception ex)
        {
            Entry.Logger.Warn($"初始化露西皮肤 {skinName} 失败: {ex.Message}");
        }

        return ModAnimStateMachines.Standard(
            controller,
            idleName: "standing",
            deadName: "die",
            hitName: "Fall down",
            attackName: "necklace1",
            castName: "necklace1",
            relaxedName: "Rest");
    }

    public override List<string> GetArchitectAttackVfx()
    {
        return
        [
            "vfx/vfx_attack_slash",
            "vfx/vfx_attack_blunt"
        ];
    }
}
