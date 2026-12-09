#if UNITY_EDITOR
using System.IO;
using MUPrototype.Battle.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Linq;

namespace MUPrototype.Battle.Editor
{
    public static class BattleUIPrefabMigration
    {
        const string Root = "Assets/MUPrototype/Prefabs/UI";
        const string ItemRoot = Root + "/Items";
        const string GuiRoot = "Assets/MUPrototype/Art/GUI_Parts";
        static readonly Color Panel = new Color(.025f, .028f, .045f, .91f);
        static readonly Color Gold = new Color(.94f, .67f, .18f);
        static readonly Color Red = new Color(.8f, .16f, .13f);
        static readonly Color Purple = new Color(.48f, .15f, .7f);
        static TMP_FontAsset uiFont;

        [InitializeOnLoadMethod]
        static void QueueRequestedMigration()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/BattleHUD.prefab");
                var systems=GameObject.Find("BattleSystems");
                if (prefab && prefab.transform.Find("BattleResultOverlay") && prefab.transform.Find("SafeArea/TopCenter_BossStatus/BreakGaugeView") && prefab.transform.Find("SafeArea/BossWeakPointUIRoot")
                    && prefab.transform.Find("SafeArea/TimingChannel/SkillTimingPanel") && prefab.transform.Find("SafeArea/TimingChannel/ReactionTimingBar")
                    && prefab.transform.Find("SafeArea/ReactionChoicePanel")?.GetComponent<Image>()?.sprite == GuiSprite("Gui_parts/mid_background.png")
                    && prefab.transform.Find("SafeArea/ReactionChoicePanel")?.GetComponent<HorizontalLayoutGroup>()
                    && !prefab.transform.Find("SafeArea/BottomRight_ControlPanel/AutoToggle")
                    && prefab.transform.Find("SafeArea/BottomCenter_PartyPanel/CharacterCard_BlackKnight/Portrait")?.GetComponent<Image>()?.sprite == Icon("armor_icon.png")
                    && prefab.transform.Find("SafeArea/BottomLeft_SupportPanel/SupportPortrait")?.GetComponent<Image>()?.sprite == Icon("stoune_icon.png")
                    && prefab.transform.Find("SafeArea/TopCenter_BossStatus/Portrait")?.GetComponent<Image>()?.sprite == Icon("skill_icon_03.png")
                    && AssetDatabase.LoadAssetAtPath<GameObject>(ItemRoot+"/BattleCharacterCard.prefab")?.transform.Find("DamageText")
                    && !prefab.transform.Find("SafeArea/BossWeakPointUIRoot/ActiveWeakPointList")
                    && systems&&systems.GetComponent<BattleFeedbackHooks>()&&systems.GetComponent<BattlePlaytestTelemetry>()
                    && AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/MUPrototype/Animations/BattleCharacter.controller")) return;
                RebuildBattlePrototype();
            };
        }
        static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredEditMode)return;
            EditorApplication.delayCall+=()=>{
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/BattleHUD.prefab");
                var cardPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(ItemRoot+"/BattleCharacterCard.prefab");
                var systems=GameObject.Find("BattleSystems");
                if(!prefab||!cardPrefab||!cardPrefab.transform.Find("DamageText")||!prefab.transform.Find("SafeArea/BossWeakPointUIRoot")||prefab.transform.Find("SafeArea/BossWeakPointUIRoot/ActiveWeakPointList")||
                    !prefab.transform.Find("SafeArea/TimingChannel/SkillTimingPanel")||!prefab.transform.Find("SafeArea/TimingChannel/ReactionTimingBar")||!prefab.transform.Find("SafeArea/TopCenter_BossStatus/BreakGaugeView")||
                    !systems||!systems.GetComponent<BattleFeedbackHooks>()||!systems.GetComponent<BattlePlaytestTelemetry>()||
                    !AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/MUPrototype/Animations/BattleCharacter.controller"))RebuildBattlePrototype();
            };
        }

        [MenuItem("MU Prototype/Migrate Battle UI To Prefabs")]
        public static void Migrate()
        {
            EnsureFolders();
            EnsureKoreanFont();
            var reaction = BuildReactionButton(); var card = BuildCharacterCard(); var support = BuildSupportSlot();
            var hud = BuildHUD(reaction, card, support);
            var scene = SceneManager.GetActiveScene();
            var old = GameObject.Find("BattleUICanvas"); if (old) Object.DestroyImmediate(old);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(hud, scene); instance.name = "BattleUICanvas";
            EnsureBattleCharacterAnimations();
            var systems = GameObject.Find("BattleSystems");
            var battle = systems ? systems.GetComponent<MUPrototype.Battle.Runtime.PartyBattleController>() : null;
            if(systems&&!systems.GetComponent<AudioSource>())systems.AddComponent<AudioSource>();
            if(systems&&!systems.GetComponent<BattleFeedbackHooks>())systems.AddComponent<BattleFeedbackHooks>();
            if(systems&&!systems.GetComponent<BattlePlaytestTelemetry>())systems.AddComponent<BattlePlaytestTelemetry>();
            if (battle) { var battleSo = new SerializedObject(battle); Set(battleSo, "reactionTimingConfig", EnsureTimingConfig()); battleSo.ApplyModifiedPropertiesWithoutUndo(); }
            var legacy = systems ? systems.GetComponent<PartyBattleHud>() : null; if (legacy) legacy.enabled = false;
            var view = instance.GetComponent<BattleHUDView>(); var so = new SerializedObject(view); Set(so, "controllerReference", battle); so.ApplyModifiedPropertiesWithoutUndo(); view.Bind(battle);
            if (!Object.FindFirstObjectByType<EventSystem>()) new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        }
        public static void RebuildBattlePrototype()
        {
            EditorSceneManager.OpenScene("Assets/MUPrototype/Scenes/BattlePrototype.unity", OpenSceneMode.Single);
            Migrate();
        }
        static void EnsureFolders()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "MUPrototype/Prefabs/UI/Items"));
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "MUPrototype/Prefabs/UI/Panels"));
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "MUPrototype/Prefabs/UI/Common"));
            AssetDatabase.Refresh();
        }
        static void EnsureBattleCharacterAnimations()
        {
            const string folder="Assets/MUPrototype/Animations";
            if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/MUPrototype","Animations");
            const string controllerPath=folder+"/BattleCharacter.controller";
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if(!controller)controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var machine=controller.layers[0].stateMachine;
            foreach(var child in machine.states.ToArray())machine.RemoveState(child.state);
            var idle=machine.AddState("Idle");idle.motion=LoadClip("BaseFemale@1HCombatIdle.fbx");
            var attack=machine.AddState("Skill01");attack.motion=LoadClip("BaseFemale@1HAttack.fbx");
            var skill02=machine.AddState("Skill02");skill02.motion=LoadClip("Marina@SpinningAttackLunge.FBX");
            var pain=machine.AddState("Hit");pain.motion=LoadClip("BaseFemale@1HPain.fbx");
            var death=machine.AddState("Death");death.motion=LoadClip("BaseFemale@1HDeathA.fbx");
            machine.defaultState=idle;AddReturn(attack,idle,.82f);AddReturn(skill02,idle,.9f);AddReturn(pain,idle,.88f);
            EditorUtility.SetDirty(controller);AssetDatabase.SaveAssets();
            ConfigureAnimator("BlackKnightKnight","Skin_1.fbx",controller);
            ConfigureAnimator("DarkWizardKnight","Skin_2.fbx",controller);
            ConfigureAnimator("FairyKnight","Skin_3.fbx",controller);
            EnsureAnimationSet("BlackKnight","Skin_1.fbx",controller);
            EnsureAnimationSet("DarkWizard","Skin_2.fbx",controller);
            EnsureAnimationSet("Fairy","Skin_3.fbx",controller);
        }
        static AnimationClip LoadClip(string file)
        {
            string path="Assets/MUPrototype/Art/Characters/Femail knight/Models/RootAnimsFemale/"+file;
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(x=>!x.name.StartsWith("__preview__"));
        }
        static void AddReturn(AnimatorState from,AnimatorState idle,float exitTime)
        {
            var transition=from.AddTransition(idle);transition.hasExitTime=true;transition.exitTime=exitTime;transition.duration=.12f;
        }
        static void ConfigureAnimator(string objectName,string avatarFile,RuntimeAnimatorController controller)
        {
            var go=GameObject.Find(objectName);if(!go)return;
            var animator=go.GetComponent<Animator>();if(!animator)animator=go.AddComponent<Animator>();
            animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            string avatarPath="Assets/MUPrototype/Art/Characters/Fantasy knight/Base mesh/"+avatarFile;
            animator.avatar=AssetDatabase.LoadAllAssetsAtPath(avatarPath).OfType<Avatar>().FirstOrDefault();
            animator.runtimeAnimatorController=animator.avatar&&animator.avatar.isValid?controller:null;
            if(!go.GetComponent<BattleAnimationController>())go.AddComponent<BattleAnimationController>();
            EditorUtility.SetDirty(go);
        }
        static void EnsureAnimationSet(string name,string avatarFile,RuntimeAnimatorController controller)
        {
            string path=$"Assets/MUPrototype/Animations/{name}AnimationSet.asset";
            var set=AssetDatabase.LoadAssetAtPath<MUPrototype.Battle.Runtime.BattleAnimationSet>(path);
            if(!set){set=ScriptableObject.CreateInstance<MUPrototype.Battle.Runtime.BattleAnimationSet>();AssetDatabase.CreateAsset(set,path);}
            set.baseController=controller;set.avatar=AssetDatabase.LoadAllAssetsAtPath("Assets/MUPrototype/Art/Characters/Fantasy knight/Base mesh/"+avatarFile).OfType<Avatar>().FirstOrDefault();
            set.idleClip=LoadClip("BaseFemale@1HCombatIdle.fbx");set.skill01Clip=LoadClip("BaseFemale@1HAttack.fbx");set.skill02Clip=LoadClip("Marina@SpinningAttackLunge.FBX");
            set.hitClip=LoadClip("BaseFemale@1HPain.fbx");set.deathClip=LoadClip("BaseFemale@1HDeathA.fbx");set.guardClip=null;set.evadeClip=null;set.parryClip=null;set.victoryClip=null;
            EditorUtility.SetDirty(set);AssetDatabase.SaveAssets();
        }
        static void EnsureKoreanFont()
        {
            const string fontPath = "Assets/MUPrototype/UI/Battle/Fonts/MalgunGothic.ttf";
            const string assetPath = "Assets/MUPrototype/UI/Battle/Fonts/MalgunGothic SDF.asset";
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "MUPrototype/UI/Battle/Fonts"));
            if (!File.Exists(fontPath))
            {
                string source = new[] { "C:/Windows/Fonts/malgun.ttf", "C:/Windows/Fonts/malgunbd.ttf" }.FirstOrDefault(File.Exists);
                if (!string.IsNullOrEmpty(source)) File.Copy(source, fontPath, true);
            }
            AssetDatabase.Refresh();
            uiFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (uiFont)
            {
                var fontSo = new SerializedObject(uiFont); var atlases = fontSo.FindProperty("m_AtlasTextures");
                if (atlases == null || atlases.arraySize == 0 || atlases.GetArrayElementAtIndex(0).objectReferenceValue == null) { AssetDatabase.DeleteAsset(assetPath); uiFont = null; }
            }
            if (!uiFont)
            {
                var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
                if (sourceFont)
                {
                    uiFont = TMP_FontAsset.CreateFontAsset(sourceFont); uiFont.name = "MalgunGothic SDF"; uiFont.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                    var atlas = uiFont.atlasTexture; var material = uiFont.material;
                    AssetDatabase.CreateAsset(uiFont, assetPath);
                    if (atlas) { atlas.name = "MalgunGothic Atlas"; AssetDatabase.AddObjectToAsset(atlas, uiFont); }
                    if (material) { material.name = "MalgunGothic Material"; AssetDatabase.AddObjectToAsset(material, uiFont); }
                    EditorUtility.SetDirty(uiFont); AssetDatabase.SaveAssets(); AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                }
            }
            if (uiFont && TMP_Settings.fallbackFontAssets != null && !TMP_Settings.fallbackFontAssets.Contains(uiFont)) { TMP_Settings.fallbackFontAssets.Add(uiFont); EditorUtility.SetDirty(TMP_Settings.instance); }
        }
        static MUPrototype.Battle.Runtime.ReactionTimingConfig EnsureTimingConfig()
        {
            const string path="Assets/MUPrototype/Data/ReactionTimingConfig.asset";var config=AssetDatabase.LoadAssetAtPath<MUPrototype.Battle.Runtime.ReactionTimingConfig>(path);
            if(!config){config=ScriptableObject.CreateInstance<MUPrototype.Battle.Runtime.ReactionTimingConfig>();AssetDatabase.CreateAsset(config,path);}
            config.Duration=1.8f;config.ImpactPoint=.82f;config.SelectionDuration=1.5f;
            config.GuardSuccessRange=new Vector2(.30f,.82f);config.EvadeSuccessRange=new Vector2(.58f,.82f);
            config.ParrySuccessRange=new Vector2(.76f,.86f);config.PerfectParryRange=new Vector2(.805f,.835f);
            config.AllowKeyboardInput=true;config.AllowPointerInput=true;
            EditorUtility.SetDirty(config);AssetDatabase.SaveAssets();return config;
        }
        static GameObject BuildHUD(GameObject reactionPrefab, GameObject cardPrefab, GameObject supportPrefab)
        {
            var root = new GameObject("BattleHUDCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(BattleHUDView), typeof(BattleHUDController), typeof(UIClickShockwaveVFX));
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 20;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; scaler.matchWidthOrHeight = .5f;
            var safe = Rect(root, "SafeArea", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); safe.AddComponent<SafeAreaFitter>(); var hudGroup=safe.AddComponent<CanvasGroup>();
            var bossTelegraphChannel = Rect(safe, "BossTelegraphChannel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var timingChannel = Rect(safe, "TimingChannel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var resultChannel = Rect(safe, "ResultChannel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var notificationChannel = Rect(safe, "NotificationChannel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var overlay = Rect(safe, "Center_BattleOverlay", new Vector2(.18f, .2f), new Vector2(.86f, .82f), Vector2.zero, Vector2.zero);
            var frame = Box(overlay, "BattleAreaFrame", Vector2.zero, Vector2.one, new Color(Gold.r, Gold.g, Gold.b, .09f)); frame.GetComponent<Image>().raycastTarget = false;
            var choice = Box(safe, "ReactionChoicePanel", new Vector2(.27f, .055f), new Vector2(.73f, .225f), Panel);
            choice.AddComponent<CanvasGroup>();
            var choiceLayout = choice.AddComponent<HorizontalLayoutGroup>(); choiceLayout.spacing = 10; choiceLayout.padding = new RectOffset(10, 10, 10, 10); choiceLayout.childControlWidth = true; choiceLayout.childForceExpandWidth = true; choiceLayout.childControlHeight = true; choiceLayout.childForceExpandHeight = true;
            var choiceView = choice.AddComponent<ReactionChoiceView>(); var choiceButtons = new ReactionButtonView[3];
            for (int i = 0; i < 3; i++) { var go = (GameObject)PrefabUtility.InstantiatePrefab(reactionPrefab); go.transform.SetParent(choice.transform, false); go.name = i == 0 ? "GuardButton" : i == 1 ? "EvadeButton" : "ParryButton"; choiceButtons[i] = go.GetComponent<ReactionButtonView>(); }
            BindArray(choiceView, "buttons", choiceButtons);
            var timer = Box(overlay, "ReactionTimerPanel", new Vector2(.32f, .04f), new Vector2(.68f, .23f), Panel); var timerView = timer.AddComponent<ReactionTimerView>();
            var radial = Box(timer, "RadialTimer", new Vector2(.04f, .12f), new Vector2(.23f, .88f), Gold).GetComponent<Image>(); radial.type = Image.Type.Filled; radial.fillMethod = Image.FillMethod.Radial360;
            var remain = Label(timer, "RemainingSeconds", "3.0", 30, new Vector2(.04f, .12f), new Vector2(.23f, .88f), Color.white);
            Label(timer, "Prompt", "강조된 구간에 맞춰 입력하세요.", 24, new Vector2(.25f, .12f), new Vector2(.96f, .88f), Color.white);
            Bind(timerView, "radialFill", radial); Bind(timerView, "remainingText", remain);
            timer.SetActive(false);
            var timingBarRoot = Box(timingChannel, "ReactionTimingBar", new Vector2(.28f, .27f), new Vector2(.72f, .35f), new Color(.025f,.028f,.04f,.94f)); var timingBarView = timingBarRoot.AddComponent<ReactionTimingBarView>(); var timingGroup = timingBarRoot.AddComponent<CanvasGroup>();
            var bar = Box(timingBarRoot,"Background",new Vector2(.04f,.2f),new Vector2(.96f,.68f),new Color(.015f,.015f,.015f,1));
            var successColor=new Color(.95f,.36f,.08f,1f);var perfectColor=new Color(1f,.92f,.02f,1f);
            var guardLane=Box(bar,"GuardWindow",new Vector2(.25f,.08f),new Vector2(.78f,.92f),successColor);var evadeLane=Box(bar,"EvadeWindow",new Vector2(.38f,.08f),new Vector2(.67f,.92f),successColor);var parryLane=Box(bar,"ParryWindow",new Vector2(.47f,.08f),new Vector2(.58f,.92f),successColor);var perfectLane=Box(bar,"PerfectWindow",new Vector2(.515f,.08f),new Vector2(.545f,.92f),perfectColor);
            var impact=Box(bar,"ImpactPoint",new Vector2(.82f,0),new Vector2(.82f,1),new Color(1f,.15f,.12f,.9f));impact.GetComponent<RectTransform>().sizeDelta=new Vector2(4,0);var cursor=Box(bar,"MovingCursor",Vector2.zero,new Vector2(0,1),Color.white);cursor.GetComponent<RectTransform>().sizeDelta=new Vector2(5,0);var marker=Box(bar,"InputMarker",Vector2.zero,new Vector2(0,1),new Color(1f,.2f,.15f));marker.GetComponent<RectTransform>().sizeDelta=new Vector2(8,0);marker.SetActive(false);
            var selectedName=Label(timingBarRoot,"SelectedReactionName","가드",18,new Vector2(.04f,.7f),new Vector2(.2f,.98f),Gold);selectedName.alignment=TextAlignmentOptions.Left;var instruction=Label(timingBarRoot,"Instruction","타이밍에 맞춰 클릭하세요",15,new Vector2(.2f,.7f),new Vector2(.68f,.98f),Color.white);instruction.alignment=TextAlignmentOptions.Left;var remainTiming=Label(timingBarRoot,"RemainingTime","1.8",18,new Vector2(.84f,.7f),new Vector2(.96f,.98f),Color.white);var timingResult=Label(timingBarRoot,"Result","",15,new Vector2(.68f,.7f),new Vector2(.84f,.98f),Color.white);var timingDebug=Label(timingBarRoot,"Debug","",11,new Vector2(.04f,0),new Vector2(.96f,.2f),Color.gray);
            Bind(timingBarView,"guardWindow",guardLane.GetComponent<RectTransform>());Bind(timingBarView,"evadeWindow",evadeLane.GetComponent<RectTransform>());Bind(timingBarView,"parryWindow",parryLane.GetComponent<RectTransform>());Bind(timingBarView,"perfectWindow",perfectLane.GetComponent<RectTransform>());Bind(timingBarView,"impactPoint",impact.GetComponent<RectTransform>());Bind(timingBarView,"cursor",cursor.GetComponent<RectTransform>());Bind(timingBarView,"inputMarker",marker.GetComponent<RectTransform>());Bind(timingBarView,"remainingTimeText",remainTiming);Bind(timingBarView,"resultText",timingResult);Bind(timingBarView,"debugText",timingDebug);Bind(timingBarView,"selectedReactionName",selectedName);Bind(timingBarView,"instructionText",instruction);Bind(timingBarView,"group",timingGroup);timingBarRoot.SetActive(false);
            var skillTimingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MUPrototype/Prefabs/UI/DarkMU/Panels/SkillTimingPanel.prefab");
            var skillTimingObject = skillTimingPrefab ? (GameObject)PrefabUtility.InstantiatePrefab(skillTimingPrefab) : null;
            if (skillTimingObject) { skillTimingObject.transform.SetParent(timingChannel.transform, false); skillTimingObject.name = "SkillTimingPanel"; SetRect(skillTimingObject, new Vector2(.28f, .27f), new Vector2(.72f, .43f)); skillTimingObject.SetActive(false); }
            var skillTimingView = skillTimingObject ? skillTimingObject.GetComponent<SkillTimingView>() : null;
            var telegraph = Box(bossTelegraphChannel, "BossAttackTelegraph", new Vector2(.3f, .72f), new Vector2(.7f, .94f), new Color(.08f, .02f, .02f, .88f)); var telegraphView = telegraph.AddComponent<BossAttackTelegraphView>();
            var attackName = Label(telegraph, "AttackName", "파멸의 내려찍기", 34, new Vector2(.04f, .54f), new Vector2(.96f, .96f), new Color(1f, .4f, .25f)); var attackDetail = Label(telegraph, "AttackDetail", "단일 대상 · 1회 공격", 23, new Vector2(.04f, .25f), new Vector2(.96f, .58f), Color.white); var attackTarget = Label(telegraph, "AttackTarget", "대상  흑기사", 21, new Vector2(.04f, .03f), new Vector2(.96f, .3f), Gold); Bind(telegraphView, "attackName", attackName); Bind(telegraphView, "detail", attackDetail); Bind(telegraphView, "target", attackTarget);

            var support = (GameObject)PrefabUtility.InstantiatePrefab(supportPrefab); support.transform.SetParent(safe.transform, false); support.name = "BottomLeft_SupportPanel"; SetRect(support, new Vector2(.025f, .04f), new Vector2(.145f, .25f));
            SetImageSprite(support.transform, "SupportPortrait", Icon("stoune_icon.png"));
            SetImageSprite(support.transform, "SupportSkillIcon", Icon("skill_icon_04.png"));
            var party = Rect(safe, "BottomCenter_PartyPanel", new Vector2(.16f, .04f), new Vector2(.81f, .205f), Vector2.zero, Vector2.zero);
            var partyLayout = party.AddComponent<HorizontalLayoutGroup>(); partyLayout.spacing = 10; partyLayout.childAlignment = TextAnchor.LowerCenter; partyLayout.childControlWidth = true; partyLayout.childForceExpandWidth = true; partyLayout.childControlHeight = true;
            string[] fixedCardNames={"CharacterCard_BlackKnight","CharacterCard_DarkWizard","CharacterCard_Fairy"};
            string[] portraitFiles={"armor_icon.png","skill_icon_04.png","weapon_icon.png"};
            string[,] skillFiles={{"skill_icon_01.png","skill_icon_02.png","skill_icon_03.png"},{"skill_icon_03.png","skill_icon_04.png","skill_icon_02.png"},{"skill_icon_02.png","skill_icon_04.png","skill_icon_01.png"}};
            for(int i=0;i<fixedCardNames.Length;i++){var fixedCard=(GameObject)PrefabUtility.InstantiatePrefab(cardPrefab);fixedCard.transform.SetParent(party.transform,false);fixedCard.name=fixedCardNames[i];PresetCardArt(fixedCard,portraitFiles[i],skillFiles[i,0],skillFiles[i,1],skillFiles[i,2]);fixedCard.SetActive(true);}

            var control = Box(safe, "BottomRight_ControlPanel", new Vector2(.835f, .05f), new Vector2(.975f, .25f), Panel);
            var chaos = Box(control, "ChaosGauge", new Vector2(.1f, .12f), new Vector2(.9f, .88f), new Color(.08f, .05f, .12f, 1)); Label(chaos, "Title", "카오스 게이지", 20, new Vector2(0, .65f), new Vector2(1, 1), Color.white); var fill = Box(chaos, "Fill", new Vector2(.04f, .2f), new Vector2(.96f, .58f), Purple).GetComponent<Image>(); fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; var glow = Box(chaos, "ReadyGlow", new Vector2(.02f, .15f), new Vector2(.98f, .63f), new Color(1f, .6f, 1f, .5f)).GetComponent<Image>(); glow.gameObject.SetActive(false); var chaosValue = Label(chaos, "Value", "25%", 20, new Vector2(.04f, .15f), new Vector2(.96f, .62f), Color.white); chaosValue.alignment = TextAlignmentOptions.Center; var gain = Label(chaos, "Gain", "+15%", 16, new Vector2(.42f, .58f), new Vector2(.72f, .92f), Gold); gain.gameObject.SetActive(false); var ready = Label(chaos, "Ready", "연계기 사용 가능", 13, new Vector2(.05f, 0), new Vector2(.95f, .22f), Color.white); ready.gameObject.SetActive(false); var chaosView = chaos.AddComponent<ChaosGaugeView>(); Bind(chaosView, "fill", fill); Bind(chaosView, "glow", glow); Bind(chaosView, "valueText", chaosValue); Bind(chaosView, "gainText", gain); Bind(chaosView, "readyText", ready);
            var guide = Box(safe, "Bottom_GuideBar", new Vector2(.02f, 0), new Vector2(.98f, .035f), new Color(.02f, .02f, .03f, .96f)); Label(guide, "WarningIcon", "!", 22, new Vector2(0, 0), new Vector2(.045f, 1), Red); var guideText = Label(guide, "GuideText", "전투는 플레이어턴, 적턴 순서대로 진행되며, 각 캐릭터는 액티브 스킬 2개와 패시브 스킬 1개를 보유합니다.", 18, new Vector2(.04f, 0), new Vector2(.98f, 1), Color.white); guideText.alignment = TextAlignmentOptions.Left; var guideView = guide.AddComponent<BattleGuideBarView>(); Bind(guideView, "guideText", guideText);
            var result = Box(overlay, "ReactionResultPanel", new Vector2(.3f, .4f), new Vector2(.7f, .62f), Panel); var resultText = Label(result, "ResultText", "PERFECT", 42, Vector2.zero, Vector2.one, Gold); result.SetActive(false);
            var toast = Box(overlay, "ReactionToast", new Vector2(.4f, .52f), new Vector2(.7f, .62f), new Color(.02f, .02f, .03f, .9f)); var toastGroup = toast.AddComponent<CanvasGroup>(); var toastText = Label(toast, "ToastText", "패링 성공", 28, Vector2.zero, Vector2.one, Gold); var toastView = toast.AddComponent<ReactionToastView>(); Bind(toastView, "group", toastGroup); Bind(toastView, "label", toastText); toast.SetActive(false);
            result.transform.SetParent(resultChannel.transform, false);
            toast.transform.SetParent(notificationChannel.transform, false);
            var weaknessPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MUPrototype/Prefabs/UI/DarkMU/Panels/WeaknessNotification.prefab");
            var weaknessObject = weaknessPrefab ? (GameObject)PrefabUtility.InstantiatePrefab(weaknessPrefab) : null;
            if (weaknessObject) { weaknessObject.transform.SetParent(notificationChannel.transform, false); weaknessObject.name = "WeaknessNotification"; SetRect(weaknessObject, new Vector2(.35f, .55f), new Vector2(.65f, .66f)); weaknessObject.SetActive(false); }
            var weaknessView = weaknessObject ? weaknessObject.GetComponent<ReactionToastView>() : null;
            var pointPrefab = BuildReactionPoint(); var pointContainer = Rect(safe, "BossWeakPointUIRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); var pointOverlay = pointContainer.AddComponent<ReactionPointOverlayView>();
            var worldMarkerContainer=Rect(pointContainer,"WorldMarkerContainer",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            Bind(pointOverlay,"canvas",canvas);Bind(pointOverlay,"container",worldMarkerContainer.GetComponent<RectTransform>());Bind(pointOverlay,"pointPrefab",pointPrefab.GetComponent<ReactionPointView>());
            var bossPanel=Box(safe,"TopRight_BossStatus",new Vector2(.79f,.86f),new Vector2(.985f,.985f),new Color(.06f,.015f,.018f,.94f));var bossStatusView=bossPanel.AddComponent<BossStatusView>();var bossPortrait=Box(bossPanel,"Portrait",new Vector2(.025f,.12f),new Vector2(.27f,.88f),new Color(.45f,.06f,.06f,1)).GetComponent<Image>();var bossName=Label(bossPanel,"BossName","BOSS",22,new Vector2(.3f,.65f),new Vector2(.97f,.94f),Color.white);bossName.alignment=TextAlignmentOptions.Left;var hpBack=Box(bossPanel,"HPBack",new Vector2(.3f,.31f),new Vector2(.96f,.52f),new Color(.12f,.02f,.02f,1));var delayedHp=Box(hpBack,"DelayedHP",Vector2.zero,Vector2.one,new Color(1f,.55f,.15f,1)).GetComponent<Image>();delayedHp.type=Image.Type.Filled;delayedHp.fillMethod=Image.FillMethod.Horizontal;var hp=Box(hpBack,"HP",Vector2.zero,Vector2.one,new Color(.8f,.08f,.08f,1)).GetComponent<Image>();hp.type=Image.Type.Filled;hp.fillMethod=Image.FillMethod.Horizontal;var hpText=Label(bossPanel,"HPText","100,000 / 100,000",16,new Vector2(.3f,.05f),new Vector2(.82f,.3f),Color.white);hpText.alignment=TextAlignmentOptions.Left;var percent=Label(bossPanel,"Percent","100%",16,new Vector2(.8f,.05f),new Vector2(.97f,.3f),Color.white);var defeated=Label(bossPanel,"Defeated","처치",17,new Vector2(.73f,.65f),new Vector2(.97f,.94f),Gold);defeated.gameObject.SetActive(false);var phase=Label(bossPanel,"Phase","",12,new Vector2(.3f,.52f),new Vector2(.55f,.68f),Color.gray);var damage=Label(bossPanel,"Damage","",18,new Vector2(.55f,.48f),new Vector2(.85f,.7f),new Color(1f,.35f,.2f));damage.gameObject.SetActive(false);var hitFlash=Box(bossPanel,"HitFlash",Vector2.zero,Vector2.one,new Color(1f,0,0,0)).GetComponent<Image>();hitFlash.raycastTarget=false;Bind(bossStatusView,"portrait",bossPortrait);Bind(bossStatusView,"hpFill",hp);Bind(bossStatusView,"delayedFill",delayedHp);Bind(bossStatusView,"hitFlash",hitFlash);Bind(bossStatusView,"bossName",bossName);Bind(bossStatusView,"hpText",hpText);Bind(bossStatusView,"percentText",percent);Bind(bossStatusView,"phaseText",phase);Bind(bossStatusView,"defeatedText",defeated);Bind(bossStatusView,"damageText",damage);
            bossPortrait.sprite=Icon("skill_icon_03.png");bossPortrait.color=Color.white;bossPortrait.preserveAspect=true;
            var resultOverlayRoot=Box(root,"BattleResultOverlay",Vector2.zero,Vector2.one,new Color(0,0,0,.62f));var resultCanvas=resultOverlayRoot.AddComponent<Canvas>();resultCanvas.overrideSorting=true;resultCanvas.sortingOrder=500;resultOverlayRoot.AddComponent<GraphicRaycaster>();var resultGroup=resultOverlayRoot.AddComponent<CanvasGroup>();resultGroup.alpha=1;resultGroup.interactable=true;resultGroup.blocksRaycasts=true;var resultOverlayView=resultOverlayRoot.AddComponent<BattleResultOverlayView>();var resultTitle=Label(resultOverlayRoot,"ResultTitle","전투 승리",46,new Vector2(.3f,.57f),new Vector2(.7f,.7f),Color.white);var resultSummary=Label(resultOverlayRoot,"ResultSummary","보스를 처치했습니다.",20,new Vector2(.3f,.5f),new Vector2(.7f,.58f),Color.gray);var restartBorder=Box(resultOverlayRoot,"RestartGlow",new Vector2(.418f,.355f),new Vector2(.582f,.445f),Gold);restartBorder.GetComponent<Image>().raycastTarget=false;var restart=Box(resultOverlayRoot,"RestartButton",new Vector2(.42f,.36f),new Vector2(.58f,.44f),new Color(.06f,.045f,.08f,1));var restartButton=restart.AddComponent<Button>();restart.AddComponent<RestartButtonDiagnostics>();var colors=restartButton.colors;colors.normalColor=new Color(.12f,.09f,.16f,1);colors.highlightedColor=new Color(.34f,.2f,.5f,1);colors.pressedColor=new Color(.65f,.42f,.15f,1);colors.disabledColor=new Color(.2f,.2f,.2f,.7f);restartButton.colors=colors;Label(restart,"Label","다시 시작",32,Vector2.zero,Vector2.one,Color.white);Bind(resultOverlayView,"title",resultTitle);Bind(resultOverlayView,"summary",resultSummary);Bind(resultOverlayView,"restartButton",restartButton);resultOverlayRoot.transform.SetAsLastSibling();resultOverlayRoot.SetActive(false);

            var breakPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MUPrototype/Prefabs/UI/DarkMU/Panels/BreakGaugeView.prefab");
            var breakObject = breakPrefab ? (GameObject)PrefabUtility.InstantiatePrefab(breakPrefab) : null;
            if (breakObject) { breakObject.transform.SetParent(bossPanel.transform, false); breakObject.name = "BreakGaugeView"; SetRect(breakObject, new Vector2(.3f, -.36f), new Vector2(.96f, -.04f)); }
            var breakView = breakObject ? breakObject.GetComponent<BreakGaugeView>() : null;
            resultCanvas.sortingOrder=1000;
            var view = root.GetComponent<BattleHUDView>(); var so = new SerializedObject(view);
            Set(so, "battleOverlay", overlay); Set(so, "reactionChoicePanel", choice); Set(so, "reactionTimerPanel", timingBarRoot); Set(so, "supportPanel", support); Set(so, "partyPanel", party); Set(so, "controlPanel", control); Set(so, "guideBar", guide); Set(so, "resultPanel", result);
            Set(so, "reactionChoice", choiceView); Set(so, "reactionTimer", timerView); Set(so, "supportSlot", support.GetComponent<SupportSlotView>()); Set(so, "autoToggle", null); Set(so, "chaosGauge", chaosView); Set(so, "battleGuide", guideView); Set(so, "partyContainer", party.GetComponent<RectTransform>()); Set(so, "characterCardPrefab", null); Set(so, "resultText", resultText); Set(so, "attackTelegraph", telegraphView); Set(so, "reactionToast", toastView); Set(so, "reactionPointOverlay", pointOverlay); Set(so, "hudCanvasGroup", hudGroup); so.ApplyModifiedPropertiesWithoutUndo();
            choice.transform.SetAsLastSibling();
            Set(so, "blackKnightPortrait", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MUPrototype/Art/GUI_Parts/Icons/armor_icon.png"));
            Set(so, "darkWizardPortrait", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MUPrototype/Art/GUI_Parts/Icons/skill_icon_04.png"));
            Set(so, "fairyPortrait", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MUPrototype/Art/GUI_Parts/Icons/weapon_icon.png"));
            Set(so, "bossPortrait", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MUPrototype/Art/GUI_Parts/Icons/skill_icon_03.png"));
            Set(so, "supportPortrait", Icon("stoune_icon.png")); Set(so, "supportSkillIcon", Icon("skill_icon_04.png"));
            var iconProp = so.FindProperty("activeSkillIcons"); iconProp.arraySize = 4;
            for (int i = 0; i < 4; i++) iconProp.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/MUPrototype/Art/GUI_Parts/Icons/skill_icon_0{i + 1}.png");
            Set(so,"bossStatus",bossStatusView);Set(so,"timingBar",timingBarView);Set(so,"skillTiming",skillTimingView);Set(so,"weaknessNotification",weaknessView);Set(so,"breakGauge",breakView);Set(so,"resultOverlay",resultOverlayView);
            Set(so,"traumaCutscene",AssetDatabase.LoadAssetAtPath<UnityEngine.Video.VideoClip>("Assets/MUPrototype/Art/CutScene/trauma_cutScene.mp4"));
            so.ApplyModifiedPropertiesWithoutUndo();
            var clickVfxSo=new SerializedObject(root.GetComponent<UIClickShockwaveVFX>());Set(clickVfxSo,"shockwavePrefab",AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MUPrototype/Art/VFX/FreeQuickEffects/Prefabs/vfx_Shockwave_01.prefab"));clickVfxSo.ApplyModifiedPropertiesWithoutUndo();
            var path = Root + "/BattleHUD.prefab"; var prefab = PrefabUtility.SaveAsPrefabAsset(root, path); Object.DestroyImmediate(root); return prefab;
        }
        static GameObject BuildReactionButton()
        {
            var root = new GameObject("ReactionButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(ReactionButtonView)); root.GetComponent<Image>().color = Panel; ApplyGuiPart(root.GetComponent<Image>(), root.name, Panel.a); root.GetComponent<LayoutElement>().preferredHeight = 100;
            var icon = Box(root, "Icon", new Vector2(.04f, .18f), new Vector2(.28f, .82f), Gold).GetComponent<Image>(); var glow = Box(root, "SelectedGlow", Vector2.zero, Vector2.one, new Color(1f, .72f, .18f, .2f)).GetComponent<Image>(); glow.raycastTarget = false; glow.gameObject.SetActive(false);
            var title = Label(root, "Title", "가드", 22, new Vector2(.31f, .5f), new Vector2(.96f, .92f), Gold); title.alignment = TextAlignmentOptions.Left; var desc = Label(root, "Description", "피해 감소", 16, new Vector2(.31f, .08f), new Vector2(.96f, .52f), Color.white); desc.alignment = TextAlignmentOptions.Left;
            desc.textWrappingMode = TextWrappingModes.Normal; desc.overflowMode = TextOverflowModes.Overflow;
            var view = root.GetComponent<ReactionButtonView>(); Bind(view, "button", root.GetComponent<Button>()); Bind(view, "icon", icon); Bind(view, "selectedGlow", glow); Bind(view, "title", title); Bind(view, "description", desc);
            return Save(root, ItemRoot + "/ReactionButton.prefab");
        }
        static GameObject BuildCharacterCard()
        {
            var root = new GameObject("BattleCharacterCard", typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(CanvasGroup), typeof(BattleCharacterCardView)); root.GetComponent<Image>().color = Panel; ApplyGuiPart(root.GetComponent<Image>(), root.name, Panel.a); root.GetComponent<LayoutElement>().preferredHeight = 170;
            var frame = Box(root, "Frame", Vector2.zero, Vector2.one, new Color(.3f, .22f, .12f, .5f)).GetComponent<Image>(); frame.raycastTarget = false; var glow = Box(root, "SelectionGlow", Vector2.zero, Vector2.one, new Color(1f, .7f, .15f, .2f)); glow.SetActive(false);
            var current = Box(root, "CurrentTurnLabel", new Vector2(.72f, .84f), new Vector2(.98f, .99f), Gold); Label(current, "Text", "현재 행동", 11, Vector2.zero, Vector2.one, new Color(.08f, .06f, .03f)); current.SetActive(false);
            var portrait = Box(root, "Portrait", new Vector2(.02f, .05f), new Vector2(.31f, .96f), Color.gray).GetComponent<Image>(); var level = Label(root, "LevelClass", "LV. 60  흑기사", 12, new Vector2(.33f, .79f), new Vector2(.97f, .96f), new Color(.72f,.7f,.64f)); level.alignment=TextAlignmentOptions.Left; var name = Label(root, "Name", "흑기사", 18, new Vector2(.33f, .62f), new Vector2(.97f, .82f), new Color(.92f,.86f,.7f)); name.alignment=TextAlignmentOptions.Left;
            var hpBack = Box(root, "HPBack", new Vector2(.33f, .51f), new Vector2(.97f, .61f), new Color(.12f, .04f, .04f, 1)); var hp = Box(hpBack, "HPFill", Vector2.zero, Vector2.one, Red).GetComponent<Image>(); hp.type = Image.Type.Filled; hp.fillMethod = Image.FillMethod.Horizontal; var hpText = Label(root, "HPText", "1000 / 1000", 11, new Vector2(.33f, .49f), new Vector2(.97f, .63f), Color.white);
            var damageText=Label(root,"DamageText","-150",20,new Vector2(.02f,.66f),new Vector2(.31f,.9f),new Color(1f,.82f,.12f));damageText.gameObject.SetActive(false);
            var buttons = new Button[2]; var icons = new Image[2]; var masks = new Image[2]; var cds = new TMP_Text[2];
            for (int i = 0; i < 2; i++) { float x=.33f+i*.325f; var b = Box(root, "ActiveSkill_" + (i + 1), new Vector2(x, .06f), new Vector2(x+.29f, .45f), new Color(.16f, .12f, .08f, 1)); buttons[i] = b.AddComponent<Button>(); icons[i] = Box(b, "Icon", new Vector2(.06f, .06f), new Vector2(.94f, .94f), Gold).GetComponent<Image>(); masks[i] = Box(b, "CooldownMask", Vector2.zero, Vector2.one, new Color(0, 0, 0, .68f)).GetComponent<Image>(); masks[i].type = Image.Type.Filled; masks[i].fillMethod = Image.FillMethod.Radial360; cds[i] = Label(b, "CooldownText", "", 22, Vector2.zero, Vector2.one, Color.white); }
            var passive = Box(root, "PassiveSkill", new Vector2(.02f, .05f), new Vector2(.31f, .96f), Color.clear); var passiveIcon = Box(passive, "Icon", Vector2.zero, Vector2.one, Color.clear).GetComponent<Image>(); var passiveName = Label(passive, "Name", "", 10, Vector2.zero, Vector2.zero, Color.clear); var passiveDesc = Label(passive, "Description", "", 10, Vector2.zero, Vector2.zero, Color.clear); passive.SetActive(false);
            var view = root.GetComponent<BattleCharacterCardView>(); Bind(view, "portrait", portrait); Bind(view, "frame", frame); Bind(view, "hpFill", hp); Bind(view, "passiveIcon", passiveIcon); Bind(view, "levelClassText", level); Bind(view, "nameText", name); Bind(view, "hpText", hpText);Bind(view,"damageText",damageText); Bind(view, "passiveName", passiveName); Bind(view, "passiveDescription", passiveDesc); Bind(view, "selectionGlow", glow); Bind(view, "currentTurnLabel", current); Bind(view, "contentGroup", root.GetComponent<CanvasGroup>()); BindArray(view, "skillButtons", buttons); BindArray(view, "skillIcons", icons); BindArray(view, "cooldownMasks", masks); BindArray(view, "cooldownTexts", cds);
            PresetCardArt(root,"armor_icon.png","skill_icon_01.png","skill_icon_02.png","skill_icon_03.png");
            return Save(root, ItemRoot + "/BattleCharacterCard.prefab");
        }
        static GameObject BuildReactionPoint()
        {
            var root = new GameObject("WeakPointWorldMarker", typeof(RectTransform), typeof(Image), typeof(Button), typeof(ReactionPointView)); root.GetComponent<RectTransform>().sizeDelta = new Vector2(168, 72); root.GetComponent<Image>().color = new Color(.03f, .02f, .04f, .82f);
            var ring = Box(root, "TargetRing", new Vector2(.03f, .18f), new Vector2(.31f, .84f), Gold).GetComponent<Image>(); var title = Label(root, "Title", "코어 노출", 17, new Vector2(.34f, .55f), new Vector2(.98f, .92f), Gold); title.alignment = TextAlignmentOptions.Left;
            var bonus = Label(root, "Bonus", "피해 +50% · BR +30%", 10, new Vector2(.34f, .28f), new Vector2(.98f, .58f), Color.white); bonus.alignment = TextAlignmentOptions.Left; var turns = Label(root, "Turns", "2턴", 12, new Vector2(.34f, .02f), new Vector2(.98f, .3f), Color.gray); turns.alignment = TextAlignmentOptions.Left;
            var view = root.GetComponent<ReactionPointView>(); Bind(view, "button", root.GetComponent<Button>()); Bind(view, "ring", ring); Bind(view, "title", title); Bind(view, "bonus", bonus); Bind(view, "turns", turns);
            return Save(root, ItemRoot + "/ReactionPoint.prefab");
        }
        static GameObject BuildSupportSlot()
        {
            var root = new GameObject("SupportSlot", typeof(RectTransform), typeof(Image), typeof(Button), typeof(SupportSlotView)); root.GetComponent<Image>().color = Panel; ApplyGuiPart(root.GetComponent<Image>(), root.name, Panel.a); Label(root, "SupportTitle", "서포트", 22, new Vector2(.05f, .82f), new Vector2(.95f, .98f), Gold); var portrait = Box(root, "SupportPortrait", new Vector2(.08f, .25f), new Vector2(.68f, .8f), Color.gray).GetComponent<Image>(); var skill = Box(root, "SupportSkillIcon", new Vector2(.65f, .18f), new Vector2(.94f, .48f), Gold).GetComponent<Image>(); var mask = Box(skill.gameObject, "CooldownMask", Vector2.zero,new Vector2(1,1),new Color(0,0,0,.7f)).GetComponent<Image>(); var cd = Label(root, "CooldownText", "", 16, new Vector2(.06f, .03f), new Vector2(.94f, .22f), Color.white);
            var view = root.GetComponent<SupportSlotView>(); Bind(view, "button", root.GetComponent<Button>()); Bind(view, "portrait", portrait); Bind(view, "skillIcon", skill); Bind(view, "cooldownMask", mask); Bind(view, "title", root.transform.Find("SupportTitle").GetComponent<TMP_Text>()); Bind(view, "cooldownText", cd);
            portrait.sprite=Icon("stoune_icon.png");portrait.color=Color.white;portrait.preserveAspect=true;
            skill.sprite=Icon("skill_icon_04.png");skill.color=Color.white;skill.preserveAspect=true;
            return Save(root, ItemRoot + "/SupportSlot.prefab");
        }
        static GameObject Save(GameObject root, string path) { var prefab = PrefabUtility.SaveAsPrefabAsset(root, path); Object.DestroyImmediate(root); return prefab; }
        static GameObject Rect(GameObject parent, string name, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax) { var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent.transform, false); var rt = go.GetComponent<RectTransform>(); rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = offMin; rt.offsetMax = offMax; return go; }
        static GameObject Box(GameObject parent, string name, Vector2 min, Vector2 max, Color color)
        {
            var go = Rect(parent, name, min, max, Vector2.zero, Vector2.zero);
            var image = go.AddComponent<Image>(); image.color = color;
            ApplyGuiPart(image, name, color.a);
            return go;
        }
        static void ApplyGuiPart(Image image, string name, float alpha)
        {
            string file = null;
            if (name == "HPBack") file = "Gui_parts/Hp_frame.png";
            else if (name == "HP" || name == "HPFill" || name == "DelayedHP") file = "Gui_parts/Hp_line.png";
            else if (name == "RestartButton" || name.StartsWith("ActiveSkill_")) file = "Gui_parts/button.png";
            else if (name == "Handle" || name == "RadialTimer" || name == "TargetRing") file = "Gui_parts/lil_roundframe.png";
            else if (name == "OnGlow" || name == "CurrentGlow" || name == "SelectedGlow" || name == "ReadyGlow") file = "Gui_parts/lil_roundframe_ready.png";
            else if (name == "Frame" || name == "SelectionGlow" || name == "RestartGlow") file = "Gui_parts/button_frame.png";
            else if (name == "CurrentTurnLabel" || name == "Bottom_GuideBar") file = "Gui_parts/name_bar.png";
            else if (name.Contains("Panel") || name == "TopRight_BossStatus" || name == "ChaosGauge" || name == "SupportSlot" || name == "BattleCharacterCard" || name == "ReactionButton") file = "Gui_parts/mid_background.png";
            if (file == null) return;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(GuiRoot + "/" + file);
            if (!sprite) return;
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
        }
        static Sprite GuiSprite(string relativePath) => AssetDatabase.LoadAssetAtPath<Sprite>(GuiRoot + "/" + relativePath);
        static Sprite Icon(string file) => GuiSprite("Icons/" + file);
        static void SetImageSprite(Transform root, string path, Sprite sprite)
        {
            var target=root.Find(path);var image=target?target.GetComponent<Image>():null;if(!image||!sprite)return;
            image.sprite=sprite;image.color=Color.white;image.preserveAspect=true;
        }
        static void PresetCardArt(GameObject card,string portrait,string skill1,string skill2,string passive)
        {
            SetImageSprite(card.transform,"Portrait",Icon(portrait));
            SetImageSprite(card.transform,"ActiveSkill_1/Icon",Icon(skill1));
            SetImageSprite(card.transform,"ActiveSkill_2/Icon",Icon(skill2));
            SetImageSprite(card.transform,"PassiveSkill/Icon",Icon(passive));
        }
        static TMP_Text Label(GameObject parent, string name, string text, float size, Vector2 min, Vector2 max, Color color) { var go = Rect(parent, name, min, max, new Vector2(4, 2), new Vector2(-4, -2)); var label = go.AddComponent<TextMeshProUGUI>(); if (uiFont) label.font = uiFont; label.text = text; label.fontSize = size; label.fontSizeMin = Mathf.Max(10, size * .65f); label.enableAutoSizing = name == "GuideText"; label.alignment = TextAlignmentOptions.Center; label.color = color; label.raycastTarget = false; label.textWrappingMode = TextWrappingModes.NoWrap; label.overflowMode = TextOverflowModes.Ellipsis; return label; }
        static void SetRect(GameObject go, Vector2 min, Vector2 max) { var rt = go.GetComponent<RectTransform>(); rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = rt.offsetMax = Vector2.zero; }
        static void Set(SerializedObject so, string name, Object value) { var p = so.FindProperty(name); if (p != null) p.objectReferenceValue = value; }
        static void Bind(Object target, string field, Object value) { var so = new SerializedObject(target); Set(so, field, value); so.ApplyModifiedPropertiesWithoutUndo(); }
        static void BindArray<T>(Object target, string field, T[] values) where T : Object { var so = new SerializedObject(target); var p = so.FindProperty(field); p.arraySize = values.Length; for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i]; so.ApplyModifiedPropertiesWithoutUndo(); }
    }
}
#endif
