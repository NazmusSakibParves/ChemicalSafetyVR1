#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using ChemicalSafety.Presentable;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace ChemicalSafety.Editor
{
    /// <summary>
    /// Builds Assets/Scenes/ChemicalSafety_Presentable.unity from scratch (client demo).
    /// Never opens or saves the learning scene (ChemicalSafety_Demo.unity).
    /// </summary>
    public static partial class PresentableSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/ChemicalSafety_Presentable.unity";

        private const string ArtRoot = "Assets/Art/Presentable";

        /// <summary>Client MCQ box design (Scenarios 1-12, 2026-11-11). false + Build Presentable Scene = the previous MCQ look.</summary>
        private const bool McqNewDesign = true;
        private const string GenDir = ArtRoot + "/Generated";
        private const string XrOriginPrefabPath =
            "Assets/Samples/XR Interaction Toolkit/3.6.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        private const string HandsDir = "Assets/Samples/XR Hands/1.9.0/HandVisualizer/Models";
        private const float ModelScale = 0.337f;

        private static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();

        [MenuItem("Chemical Safety/Presentable/Build Presentable Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[Presentable] Exit Play mode first.");
                return;
            }

            Directory.CreateDirectory(GenDir);
            GenerateRedVariants();
            SolidLayer = EnsureLayer("SolidProps");
            ConfigureImports();
            ConfigureSc01Textures();
            var artPath = AssetDatabase.GetAssetPath(BuildArtAsset());
            Mats.Clear();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var art = AssetDatabase.LoadAssetAtPath<PresentableArt>(artPath);

            SetupLighting();
            var env = new GameObject("Environment_SC01").transform;
            if (Sc01UseReferenceHall)
            {
                BuildSc01Hall(env, art);
            }
            else
            {
                BuildShell(env);
                BuildFloorMarkings(env);
                BuildSideRacks(env);
                BuildSigns(env, art);
                BuildDressing(env);
            }

            var drums = BuildHeroRack(env, art, out var rackFocus, out var drumPokes);
            Sc01BakeProbe(env);
            var env2 = new GameObject("Environment_SC02").transform;
            var doors = BuildSc02Room(env2, art, out var chart, out var inspect, out var placement);
            BakeSc02ChemIcons(inspect, art); // transparent pictures of the six containers for the Scenario 2 callouts
            env2.gameObject.SetActive(false);
            var env3 = new GameObject("Environment_SC03").transform;
            var sc3 = BuildSc03Room(env3, art);
            env3.gameObject.SetActive(false);
            var env4 = new GameObject("Environment_SC04").transform;
            var sc4 = BuildSc04Room(env4, art);
            env4.gameObject.SetActive(false);
            var env5 = new GameObject("Environment_SC05").transform;
            var sc5 = BuildSc05Room(env5, art);
            env5.gameObject.SetActive(false);
            var env6 = new GameObject("Environment_SC06").transform;
            var sc6 = BuildSc06Room(env6, art);
            Sc06BakeProbe(env, env6);
            // Scenarios 13-18 get their own COPY of this finished room (before the Scenario 8/9/10 mounts are added); nothing here is changed
            ScCheckCaptureHall(env6.Find("Room"));
            // Scenario 8 (controller ray) plays in this room: its own pieces are added while the room is on (bounds need active renderers)
            var sc8r = Sc08UseFactory ? Sc08BuildRayStation(env6.Find("Room"), sc6, art) : null;
            // Scenario 9 (controller ray) plays in the same room: shower behind the learner, accident props, all hidden outside Scenario 9
            var sc9r = Sc09UseFactory ? Sc09BuildRayStation(env6.Find("Room"), sc6, art) : null;
            // Scenario 10 (controller ray) plays in the same room: spill kit on the left wall, the spill and the accident on the table, hidden outside Scenario 10
            var sc10r = Sc10UseFactory ? Sc10BuildRayStation(env6.Find("Room"), sc6, art) : null;
            env6.gameObject.SetActive(false);
            var env7 = new GameObject("Environment_SC07").transform;
            var sc7 = BuildSc07Room(env7, art);
            env7.gameObject.SetActive(false);
            var env8 = new GameObject("Environment_SC08").transform;
            var sc8 = BuildSc08Room(env8, art);
            if (Sc08BuildsFingerLab)
                Sc08BakeProbe(env, env8);
            env8.gameObject.SetActive(false);
            var env9 = new GameObject("Environment_SC09").transform;
            var sc9 = BuildSc09Room(env9, art);
            env9.gameObject.SetActive(false);
            var env10 = new GameObject("Environment_SC10").transform;
            var sc10 = BuildSc10Room(env10, art);
            if (Sc10BuildsFingerLab)
                Sc10BakeProbe(env, env10);
            env10.gameObject.SetActive(false);
            var env11 = new GameObject("Environment_SC11").transform;
            var sc11 = BuildSc11Room(env11, art);
            env11.gameObject.SetActive(false);
            var env12 = new GameObject("Environment_SC12").transform;
            var sc12 = BuildSc12Room(env12, art);
            Sc12BakeProbe(env, env12);
            env12.gameObject.SetActive(false);
            var envCheck = new GameObject("Environment_SCCHECK").transform;
            var scCheckRefs = BuildScCheckRoom(envCheck, art);
            ScCheckBakeProbe(env, envCheck);
            envCheck.gameObject.SetActive(false);
            var env19 = new GameObject("Environment_SC19").transform;
            var sc19 = BuildSc19Room(env19, art);
            Sc19BakeProbe(env, env19);
            env19.gameObject.SetActive(false);
            var env20 = new GameObject("Environment_SC20").transform;
            var sc20 = BuildSc20Room(env20, art);
            env20.gameObject.SetActive(false);
            var env21 = new GameObject("Environment_SC21").transform;
            var sc21 = BuildSc21Room(env21, art);
            env21.gameObject.SetActive(false);
            var env22 = new GameObject("Environment_SC22").transform;
            var sc22 = BuildSc22Room(env22, art);
            env22.gameObject.SetActive(false);

            var rig = BuildRig(art, out var leftController);
            var systems = new GameObject("Systems").transform;
            var im = new GameObject("XR Interaction Manager");
            im.transform.SetParent(systems);
            im.AddComponent<XRInteractionManager>();
            var es = new GameObject("EventSystem");
            es.transform.SetParent(systems);
            es.AddComponent<EventSystem>();
            es.AddComponent<XRUIInputModule>();

            var spawns = new GameObject("Spawns").transform;
            var spawnStart = Marker("Spawn_Start", spawns, new Vector3(0f, 0f, -4.2f), 0f);
            var spawnDrumView = Marker("Spawn_DrumView", spawns, new Vector3(0.5f, 0f, 2.9f), 0f);
            var spawnSc02 = Marker("Spawn_SC02", spawns, new Vector3(40f, 0f, 1.5f), 180f);
            rig.transform.SetPositionAndRotation(spawnStart.position, spawnStart.rotation);

            var flow = new GameObject("PresentableFlow").transform;
            // Centre of the yellow floor box in front of the hero rack.
            var hotspot1 = Hotspot("Hotspot_SC01", flow, art, new Vector3(0f, 0f, 4.5f));
            // SC02 "Stand Here" markers: beside the pallet (arm's reach of the containers) and in front of the
            // glass cabinet (arm's reach of the doors). Walking onto one continues the flow; otherwise the rig glides.
            var hotspotPick = Hotspot("Hotspot_SC02_Pick", flow, art, new Vector3(40.2f, 0f, -0.25f));
            var shelfStand = Marker("ShelfStand", spawns, new Vector3(40f, 0f, -1.85f), 0f); // no marker graphic

            var trolley = BuildCarrier(env, art, Sc01UseReferenceHall ? new Vector3(2.75f, 0f, 6.3f) : new Vector3(1.95f, 0f, 5.7f),
                out var carrierButton, out var carrierLoad);
            var drumButtons = new FloatingTouchButton[4];
            for (var i = 0; i < 4; i++)
            {
                var tbGo = new GameObject("TouchButton_" + (i + 1));
                tbGo.transform.SetParent(flow, false);
                tbGo.transform.position = new Vector3(drums[i].transform.position.x, 1.27f, drums[i].transform.position.z); // centred over the drum, in the gap between the drum lids (1.13) and the shelf beam (1.45)
                drumButtons[i] = tbGo.AddComponent<FloatingTouchButton>();
                SetRef(drumButtons[i], "art", art);
                // the arrow floats over the drum centre; the fingertip reaches the touch point 0.4 m toward the user,
                // on the way to the arrow
                var tso = new SerializedObject(drumButtons[i]);
                tso.FindProperty("touchOffset").vector3Value = new Vector3(0f, 0f, -0.4f);
                tso.FindProperty("pressRadius").floatValue = 0.12f;
                tso.FindProperty("hoverRadius").floatValue = 0.22f;
                tso.ApplyModifiedPropertiesWithoutUndo();
            }

            // about a metre from the rack face: the floating Touch buttons are within arm's reach
            var drumPokeStand = Marker("DrumPokeStand", spawns, new Vector3(0f, 0f, 5.1f), 0f);
            var trolleyStand = Marker("TrolleyStand", spawns, new Vector3(0.7f, 0f, 4.15f), 0f);
            // controller-ray flow: auto-placed here, about 2.7 m from the rack so the 4 drums and the side aisles are all in view
            var sc01RayStand = Marker("Sc01RayStand", spawns, new Vector3(0f, 0f, 3.5f), 0f);

            var labelPopup = Child("LabelPickPopup", flow).AddComponent<LabelPickPopup>();
            SetRef(labelPopup, "art", art);
            // Scenario 2 controller-ray flow
            var sc02RayStand = Marker("Sc02RayStand", spawns, new Vector3(40.3f, 0f, 1.3f), 180f);
            var sc02Decision = Child("Sc02DecisionBox", flow).AddComponent<Sc02DecisionBox>();
            SetRef(sc02Decision, "art", art);
            var sc02DestPopup = Child("Sc02DestPopup", flow).AddComponent<LabelPickPopup>();
            SetRef(sc02DestPopup, "art", art);

            var instruction = new GameObject("InstructionPanel");
            instruction.transform.SetParent(flow);
            instruction.transform.position = new Vector3(0f, 1.72f, -2.3f);
            SetRef(instruction.AddComponent<InstructionPanelView>(), "art", art);

            var mcq1 = Child("McqPanel_SC01", flow).AddComponent<PresentableMcqPanel>();
            SetRef(mcq1, "art", art);
            var mcq2 = Child("McqPanel_SC02", flow).AddComponent<PresentableMcqPanel>();
            SetRef(mcq2, "art", art);
            var mcq3 = Child("McqPanel_SC03", flow).AddComponent<PresentableMcqPanel>();
            SetRef(mcq3, "art", art);
            var mcq4 = Child("McqPanel_SC04", flow).AddComponent<PresentableMcqPanel>();
            SetRef(mcq4, "art", art);
            var mcq5 = Child("McqPanel_SC05", flow).AddComponent<PresentableMcqPanel>();
            SetRef(mcq5, "art", art);
            var mcq6 = Child("McqPanel_SC06", flow).AddComponent<PresentableMcqPanel>();
            SetRef(mcq6, "art", art);
            var mcq7 = Child("McqPanel_SC07", flow).AddComponent<PresentableMcqPanel>();
            SetRef(mcq7, "art", art);
            var mcq8 = Child("McqPanel_SC08", flow).AddComponent<PresentableMcqPanel>();
            SetRef(mcq8, "art", art);
            var mcq9 = Child("McqPanel_SC09", flow).AddComponent<PresentableMcqPanel>();
            SetRef(mcq9, "art", art);
            var mcq10 = Child("McqPanel_SC10", flow).AddComponent<PresentableMcqPanel>();
            SetRef(mcq10, "art", art);
            var mcq11 = Child("McqPanel_SC11", flow).AddComponent<PresentableMcqPanel>();
            SetRef(mcq11, "art", art);
            var mcq12 = Child("McqPanel_SC12", flow).AddComponent<Sc12Assessment>();
            SetRef(mcq12, "art", art);
            var mcq12s = Child("McqPanel_SC12Single", flow).AddComponent<PresentableMcqPanel>();
            SetRef(mcq12s, "art", art);
            var mcq19 = Child("McqPanel_SC19", flow).AddComponent<PresentableMcqPanel>();
            SetRef(mcq19, "art", art);
            var mcq20 = Child("McqPanel_SC20", flow).AddComponent<PresentableMcqPanel>();
            SetRef(mcq20, "art", art);
            var mcq21 = Child("McqPanel_SC21", flow).AddComponent<PresentableMcqPanel>();
            SetRef(mcq21, "art", art);
            var mcq22 = Child("McqPanel_SC22", flow).AddComponent<PresentableMcqPanel>();
            SetRef(mcq22, "art", art);

            var fader = Child("ScreenFader", flow).AddComponent<ScreenFader>();
            var subtitle = Child("Subtitle", flow).AddComponent<WorldSubtitle>();
            SetRef(subtitle, "art", art);

            var clipboard = Child("SdsClipboard", flow).AddComponent<SdsClipboardController>();
            SetRef(clipboard, "art", art);
            SetRef(clipboard, "leftHand", leftController);
            // the SDS sheet is closed at the start and after the login: only the left controller X opens / hides it
            var cso = new SerializedObject(clipboard);
            cso.FindProperty("startVisible").boolValue = !Sc01SdsStartsHidden;
            cso.ApplyModifiedPropertiesWithoutUndo();

            var directorGo = Child("PresentableDirector", flow);
            var voice = directorGo.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
            voice.volume = 1f;
            var zoom = directorGo.AddComponent<RigZoomController>();
            directorGo.AddComponent<RayVisualSuppressor>();
            directorGo.AddComponent<ControllerRayPointer>(); // idle unless PresentableInput allows the ray in the running scenario
            directorGo.AddComponent<QuestRenderTuning>();
            SetRef(directorGo.AddComponent<FingerPokeSystem>(), "art", art);
            SetRef(directorGo.AddComponent<HeadSolidGuard>(), "fader", fader);
            var director = directorGo.AddComponent<PresentableSequenceDirector>();

            var so = new SerializedObject(director);
            so.FindProperty("art").objectReferenceValue = art;
            so.FindProperty("rig").objectReferenceValue = rig.transform;
            so.FindProperty("voice").objectReferenceValue = voice;
            so.FindProperty("fader").objectReferenceValue = fader;
            so.FindProperty("subtitle").objectReferenceValue = subtitle;
            so.FindProperty("instructionPanel").objectReferenceValue = instruction.GetComponent<InstructionPanelView>();
            so.FindProperty("clipboard").objectReferenceValue = clipboard;
            so.FindProperty("zoom").objectReferenceValue = zoom;
            so.FindProperty("spawnStart").objectReferenceValue = spawnStart;
            so.FindProperty("loginScreen").objectReferenceValue = BuildLogin(flow, art);
            so.FindProperty("spawnDrumView").objectReferenceValue = spawnDrumView;
            so.FindProperty("rackFocus").objectReferenceValue = rackFocus;
            so.FindProperty("sc01RayStand").objectReferenceValue = sc01RayStand;
            so.FindProperty("hotspotSc01").objectReferenceValue = hotspot1;
            so.FindProperty("mcqSc01").objectReferenceValue = mcq1;
            so.FindProperty("spawnSc02").objectReferenceValue = spawnSc02;
            so.FindProperty("sc02RayStand").objectReferenceValue = sc02RayStand;
            so.FindProperty("sc02Decision").objectReferenceValue = sc02Decision;
            so.FindProperty("sc02DestPopup").objectReferenceValue = sc02DestPopup;
            so.FindProperty("hotspotSc02Pick").objectReferenceValue = hotspotPick;
            so.FindProperty("shelfStand").objectReferenceValue = shelfStand;
            so.FindProperty("placement").objectReferenceValue = placement;
            so.FindProperty("mcqSc02").objectReferenceValue = mcq2;
            so.FindProperty("labelPopup").objectReferenceValue = labelPopup;
            so.FindProperty("drumPokeStand").objectReferenceValue = drumPokeStand;
            so.FindProperty("flatCart").boolValue = Sc01UseReferenceHall;
            so.FindProperty("sc01GlassCard").boolValue = Sc01UseGlassCard;
            so.FindProperty("rayPanelLeftSc01").floatValue = Sc01CardsLeftOffset;
            so.FindProperty("trolley").objectReferenceValue = trolley;
            so.FindProperty("carrierButton").objectReferenceValue = carrierButton;
            so.FindProperty("carrierLoad").objectReferenceValue = carrierLoad;
            var btnProp = so.FindProperty("drumButtons");
            btnProp.arraySize = drumButtons.Length;
            for (var i = 0; i < drumButtons.Length; i++)
                btnProp.GetArrayElementAtIndex(i).objectReferenceValue = drumButtons[i];
            so.FindProperty("trolleyStand").objectReferenceValue = trolleyStand;
            so.FindProperty("envSc01").objectReferenceValue = env.gameObject;
            so.FindProperty("envSc02").objectReferenceValue = env2.gameObject;
            so.FindProperty("envSc03").objectReferenceValue = env3.gameObject;
            so.FindProperty("spawnSc03").objectReferenceValue = sc3.spawn;
            so.FindProperty("sc03InspectStand").objectReferenceValue = sc3.stand;
            so.FindProperty("sc03ScanStand").objectReferenceValue = sc3.scanStand;
            so.FindProperty("sc03RayStand").objectReferenceValue = sc3.rayStand;
            so.FindProperty("sc03Inspect").objectReferenceValue = sc3.inspect;
            so.FindProperty("sc03Detonation").objectReferenceValue = sc3.detonation;
            so.FindProperty("mcqSc03").objectReferenceValue = mcq3;
            so.FindProperty("envSc04").objectReferenceValue = env4.gameObject;
            so.FindProperty("spawnSc04").objectReferenceValue = sc4.spawn;
            so.FindProperty("gloves").objectReferenceValue = sc4.inspect;
            so.FindProperty("gloveBench").objectReferenceValue = sc4.bench;
            so.FindProperty("sc04Gate").objectReferenceValue = sc4.gate;
            so.FindProperty("sc04GateStand").objectReferenceValue = sc4.gateStand;
            so.FindProperty("mcqSc04").objectReferenceValue = mcq4;
            so.FindProperty("envSc05").objectReferenceValue = env5.gameObject;
            so.FindProperty("spawnSc05").objectReferenceValue = sc5.spawn;
            so.FindProperty("masks").objectReferenceValue = sc5.masks;
            so.FindProperty("mcqSc05").objectReferenceValue = mcq5;
            so.FindProperty("sc05Ambience").objectReferenceValue = sc5.ambience;
            SetRef(sc5.ambience, "voice", voice);
            so.FindProperty("envSc06").objectReferenceValue = env6.gameObject;
            so.FindProperty("spawnSc06").objectReferenceValue = sc6.spawn;
            so.FindProperty("sc06TableStand").objectReferenceValue = sc6.tableStand;
            so.FindProperty("sc06HoodStand").objectReferenceValue = sc6.hoodStand;
            so.FindProperty("sc06PanelStand").objectReferenceValue = sc6.panelStand;
            so.FindProperty("sc06BenchStand").objectReferenceValue = sc6.benchStand;
            so.FindProperty("sc06Pour").objectReferenceValue = sc6.pour;
            so.FindProperty("sc06Gate").objectReferenceValue = sc6.gate;
            so.FindProperty("lab").objectReferenceValue = sc6.lab;
            if (Sc0608StayAtTable && sc6.hoodSlide != null)
            {
                // no glide to the fume hood (it frightened users); the hood comes to the table instead (HoodSlide)
                so.FindProperty("hoodSlide").objectReferenceValue = sc6.hoodSlide;
                so.FindProperty("sc06MoveToHood").boolValue = false;
                so.FindProperty("sc08MoveToHood").boolValue = false;
            }

            so.FindProperty("sc06Jug").objectReferenceValue = sc6.jug;
            so.FindProperty("mcqSc06").objectReferenceValue = mcq6;
            so.FindProperty("sc06Ambience").objectReferenceValue = sc6.ambience;
            so.FindProperty("sc06Auto").objectReferenceValue = sc6.auto;
            so.FindProperty("sc06Fan").objectReferenceValue = sc6.fan;
            if (sc8r != null)
            {
                so.FindProperty("sc08Dilute").objectReferenceValue = sc8r.dilute;
                so.FindProperty("sc08PpeRay").objectReferenceValue = sc8r.ppe;
                so.FindProperty("sc08GateRay").objectReferenceValue = sc8r.gate;
            }
            if (sc9r != null)
            {
                so.FindProperty("sc09Auto").objectReferenceValue = sc9r.splash;
                so.FindProperty("sc09ShowerRay").objectReferenceValue = sc9r.shower;
                so.FindProperty("sc09VisorRay").objectReferenceValue = sc9r.visor;
                so.FindProperty("sc09GateRay").objectReferenceValue = sc9r.gate;
                so.FindProperty("sc09NearStand").objectReferenceValue = sc9r.nearStand;
                so.FindProperty("sc09ShowerStandRay").objectReferenceValue = sc9r.showerStand;
                so.FindProperty("sc09ShowerMount").objectReferenceValue = sc9r.showerMount;
            }
            if (sc10r != null)
            {
                so.FindProperty("sc10RaySpill").objectReferenceValue = sc10r.spill;
                so.FindProperty("sc10RayAccident").objectReferenceValue = sc10r.accident;
                so.FindProperty("sc10RayGate").objectReferenceValue = sc10r.gate;
                so.FindProperty("sc10RayMount").objectReferenceValue = sc10r.mount;
                so.FindProperty("sc10RayKitStand").objectReferenceValue = sc10r.kitStand;
                so.FindProperty("sc10RaySpillStand").objectReferenceValue = sc10r.spillStand;
            }
            so.FindProperty("envSc07").objectReferenceValue = env7.gameObject;
            so.FindProperty("spawnSc07").objectReferenceValue = sc7.spawn;
            so.FindProperty("sc07PillarStand").objectReferenceValue = sc7.standB;
            so.FindProperty("sc07QuestionStand").objectReferenceValue = sc7.standQ;
            so.FindProperty("sc07HeroWait").objectReferenceValue = sc7.heroWait;
            so.FindProperty("sc07FireAt").objectReferenceValue = sc7.fireAt;
            so.FindProperty("sc07HeroStart").objectReferenceValue = sc7.heroStart;
            so.FindProperty("extinguishers").objectReferenceValue = sc7.inspect;
            so.FindProperty("sc07Gate").objectReferenceValue = sc7.gate;
            so.FindProperty("sc07Crowd").objectReferenceValue = sc7.crowd;
            so.FindProperty("sc07Fire").objectReferenceValue = sc7.fire;
            so.FindProperty("sc07Ambience").objectReferenceValue = sc7.ambience;
            so.FindProperty("mcqSc07").objectReferenceValue = mcq7;
            SetRef(sc7.ambience, "voice", voice);
            so.FindProperty("envSc08").objectReferenceValue = env8.gameObject;
            so.FindProperty("spawnSc08").objectReferenceValue = sc8.spawn;
            so.FindProperty("sc08TableStand").objectReferenceValue = sc8.tableStand;
            so.FindProperty("sc08BenchStand").objectReferenceValue = sc8.benchStand;
            so.FindProperty("sc08HoodStand").objectReferenceValue = sc8.hoodStand;
            so.FindProperty("sc08PanelStand").objectReferenceValue = sc8.panelStand;
            so.FindProperty("sc08PpeStand").objectReferenceValue = sc8.ppeStand;
            so.FindProperty("sc08Lab").objectReferenceValue = sc8.lab;
            so.FindProperty("sc08Mix").objectReferenceValue = sc8.mix;
            so.FindProperty("sc08Ppe").objectReferenceValue = sc8.ppe;
            so.FindProperty("sc08Gate").objectReferenceValue = sc8.gate;
            so.FindProperty("sc08Ambience").objectReferenceValue = sc8.ambience;
            so.FindProperty("mcqSc08").objectReferenceValue = mcq8;
            if (sc8.ambience != null)
                SetRef(sc8.ambience, "voice", voice);
            so.FindProperty("envSc09").objectReferenceValue = env9.gameObject;
            so.FindProperty("spawnSc09").objectReferenceValue = sc9.spawn;
            so.FindProperty("sc09BenchStand").objectReferenceValue = sc9.benchStand;
            so.FindProperty("sc09ShowerStand").objectReferenceValue = sc9.showerStand;
            so.FindProperty("sc09Flask").objectReferenceValue = sc9.flask;
            so.FindProperty("sc09Shower").objectReferenceValue = sc9.shower;
            so.FindProperty("sc09Visor").objectReferenceValue = sc9.visor;
            so.FindProperty("sc09Guide").objectReferenceValue = sc9.guide;
            so.FindProperty("sc09Gate").objectReferenceValue = sc9.gate;
            so.FindProperty("sc09Ambience").objectReferenceValue = sc9.ambience;
            so.FindProperty("mcqSc09").objectReferenceValue = mcq9;
            if (sc9.ambience != null)
                SetRef(sc9.ambience, "voice", voice);
            so.FindProperty("envSc10").objectReferenceValue = env10.gameObject;
            so.FindProperty("spawnSc10").objectReferenceValue = sc10.spawn;
            so.FindProperty("sc10SpillStand").objectReferenceValue = sc10.spillStand;
            so.FindProperty("sc10KitStand").objectReferenceValue = sc10.kitStand;
            so.FindProperty("sc10PpeStand").objectReferenceValue = sc10.ppeStand;
            so.FindProperty("sc10PanelStand").objectReferenceValue = sc10.panelStand;
            so.FindProperty("sc10Lab").objectReferenceValue = sc10.lab;
            so.FindProperty("sc10Ppe").objectReferenceValue = sc10.ppe;
            so.FindProperty("sc10Spill").objectReferenceValue = sc10.spill;
            so.FindProperty("sc10Guide").objectReferenceValue = sc10.guide;
            so.FindProperty("sc10Gate").objectReferenceValue = sc10.gate;
            so.FindProperty("sc10Ambience").objectReferenceValue = sc10.ambience;
            so.FindProperty("mcqSc10").objectReferenceValue = mcq10;
            so.FindProperty("envSc11").objectReferenceValue = env11.gameObject;
            so.FindProperty("spawnSc11").objectReferenceValue = sc11.spawn;
            so.FindProperty("sc11YardStand").objectReferenceValue = sc11.yardStand;
            so.FindProperty("sc11GateStand").objectReferenceValue = sc11.gateStand;
            so.FindProperty("sc11OutsideStand").objectReferenceValue = sc11.outsideStand;
            so.FindProperty("sc11ExitTarget").objectReferenceValue = sc11.exitTarget;
            so.FindProperty("sc11Yard").objectReferenceValue = sc11.yard;
            so.FindProperty("sc11Guide").objectReferenceValue = sc11.guide;
            so.FindProperty("sc11Gate").objectReferenceValue = sc11.gate;
            so.FindProperty("mcqSc11").objectReferenceValue = mcq11;
            so.FindProperty("sc11YardLook").boolValue = Sc11UseYard;
            so.FindProperty("envSc12").objectReferenceValue = env12.gameObject;
            so.FindProperty("spawnSc12").objectReferenceValue = sc12.spawn;
            so.FindProperty("sc12StartStand").objectReferenceValue = sc12.startStand;
            so.FindProperty("sc12Hotspot").objectReferenceValue = sc12.hotspot;
            so.FindProperty("sc12Station").objectReferenceValue = sc12.station;
            so.FindProperty("sc12Gate").objectReferenceValue = sc12.gate;
            so.FindProperty("assessmentSc12").objectReferenceValue = mcq12;
            so.FindProperty("mcqSc12").objectReferenceValue = mcq12s;
            so.FindProperty("sc12SingleMcq").boolValue = Sc12UseSingleMcq;
            so.FindProperty("sc12RayStand").objectReferenceValue = sc12.rayStand;
            so.FindProperty("sc12CardAnchor").objectReferenceValue = sc12.cardAnchor;
            so.FindProperty("sc12RayLook").boolValue = Sc12UseRay;
            so.FindProperty("envScCheck").objectReferenceValue = envCheck.gameObject;
            so.FindProperty("spawnScCheck").objectReferenceValue = scCheckRefs.spawn;
            so.FindProperty("scCheck").objectReferenceValue = scCheckRefs.runner;
            so.FindProperty("envSc19").objectReferenceValue = Sc19Enabled ? env19.gameObject : null;
            so.FindProperty("sc19Cine").objectReferenceValue = sc19.cine;
            so.FindProperty("sc19Viewing").objectReferenceValue = sc19.viewing;
            so.FindProperty("sc19Gate").objectReferenceValue = sc19.gate;
            so.FindProperty("mcqSc19").objectReferenceValue = mcq19;
            so.FindProperty("envSc20").objectReferenceValue = Sc20Enabled ? env20.gameObject : null;
            so.FindProperty("sc20Cine").objectReferenceValue = sc20.cine;
            so.FindProperty("sc20Viewing").objectReferenceValue = sc20.viewing;
            so.FindProperty("sc20Gate").objectReferenceValue = sc20.gate;
            so.FindProperty("mcqSc20").objectReferenceValue = mcq20;
            so.FindProperty("envSc21").objectReferenceValue = Sc21Enabled ? env21.gameObject : null;
            so.FindProperty("sc21Cine").objectReferenceValue = sc21.cine;
            so.FindProperty("sc21Viewing").objectReferenceValue = sc21.viewing;
            so.FindProperty("sc21Gate").objectReferenceValue = sc21.gate;
            so.FindProperty("mcqSc21").objectReferenceValue = mcq21;
            so.FindProperty("envSc22").objectReferenceValue = Sc22Enabled ? env22.gameObject : null;
            so.FindProperty("sc22Cine").objectReferenceValue = sc22.cine;
            so.FindProperty("sc22Viewing").objectReferenceValue = sc22.viewing;
            so.FindProperty("sc22Gate").objectReferenceValue = sc22.gate;
            so.FindProperty("mcqSc22").objectReferenceValue = mcq22;
            so.FindProperty("sc22Caution").objectReferenceValue = sc22.caution;
            if (sc10.ambience != null)
                SetRef(sc10.ambience, "voice", voice);
            SetRef(sc6.ambience, "voice", voice);
            so.FindProperty("chart").objectReferenceValue = chart;
            so.FindProperty("inspect").objectReferenceValue = inspect;
            var doorProp = so.FindProperty("doors");
            doorProp.arraySize = doors.Length;
            for (var i = 0; i < doors.Length; i++)
                doorProp.GetArrayElementAtIndex(i).objectReferenceValue = doors[i];
            var pokesProp = so.FindProperty("drumPokes");
            pokesProp.arraySize = drumPokes.Length;
            for (var i = 0; i < drumPokes.Length; i++)
                pokesProp.GetArrayElementAtIndex(i).objectReferenceValue = drumPokes[i];
            var drumsProp = so.FindProperty("drums");
            drumsProp.arraySize = drums.Length;
            for (var i = 0; i < drums.Length; i++)
                drumsProp.GetArrayElementAtIndex(i).objectReferenceValue = drums[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Presentable] Built " + ScenePath);
        }

        // ---------------------------------------------------------------- imports / art

        private const string DesignerDir = ArtRoot + "/2D/Designer";

        // Designer frames are cyan; a red twin (R and B swapped) is generated for wrong states because
        // tinting a cyan sprite red just makes it dark.
        private static void GenerateRedVariants()
        {
            MakeRed("pop up screen", "UI_Red_PopupScreen");
            MakeRed("answer box", "UI_Red_AnswerBox");
            MakeRed("button", "UI_Red_Button");
        }

        private static void MakeRed(string srcName, string outName)
        {
            var src = DesignerDir + "/" + srcName + ".png";
            var dst = ArtRoot + "/2D/Generated/" + outName + ".png";
            if (!File.Exists(src))
            {
                Debug.LogWarning("[Presentable] Missing " + src);
                return;
            }

            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(src));
            var px = tex.GetPixels32();
            for (var i = 0; i < px.Length; i++)
            {
                var c = px[i];
                px[i] = new Color32(c.b, (byte)(c.g * 0.2f), (byte)(c.r * 0.6f), c.a);
            }

            tex.SetPixels32(px);
            var bytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            if (File.Exists(dst) && File.ReadAllBytes(dst).Length == bytes.Length)
                return;
            File.WriteAllBytes(dst, bytes);
            AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceSynchronousImport);
        }

        private static void ConfigureImports()
        {
            foreach (var dir in new[] { "2D/Generated", "2D/BanglaText", "2D/Designer", "2D/Env", "2D/Sc02", "2D/Sc03", "2D/Sc04", "2D/Sc05", "2D/Sc06", "2D/Sc07", "2D/Sc08", "2D/Sc09", "2D/Sc10", "2D/Sc11", "2D/Sc12", "2D/McqUi" })
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot + "/" + dir }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (ti == null)
                        continue;
                    var changed = false;
                    if (ti.textureType != TextureImporterType.Sprite)
                    {
                        ti.textureType = TextureImporterType.Sprite;
                        ti.spriteImportMode = SpriteImportMode.Single;
                        changed = true;
                    }

                    // Scenario 1 glass instruction card + button are 9-slice sprites
                    if (path.Contains("/Generated/Glass_"))
                    {
                        var borderG = path.Contains("Glass_Panel") ? new Vector4(84f, 84f, 84f, 84f) : new Vector4(56f, 56f, 56f, 56f);
                        if (ti.spriteBorder != borderG)
                        {
                            ti.spriteBorder = borderG;
                            changed = true;
                        }
                    }

                    // Scenario 5 hologram cards are 9-slice sprites
                    if (path.Contains("/Sc05/Holo_"))
                    {
                        var border = path.Contains("Holo_Panel") ? new Vector4(40f, 40f, 40f, 40f) : new Vector4(30f, 30f, 30f, 30f);
                        if (ti.spriteBorder != border)
                        {
                            ti.spriteBorder = border;
                            changed = true;
                        }
                    }

                    // Scenario 6 "Inspection completed" card: chamfered 9-slice plates
                    if (path.Contains("/Sc06/Gate_"))
                    {
                        var border6 = path.Contains("Gate_Panel") ? new Vector4(64f, 64f, 64f, 64f) : new Vector4(40f, 34f, 40f, 34f);
                        if (ti.spriteBorder != border6)
                        {
                            ti.spriteBorder = border6;
                            changed = true;
                        }
                    }

                    // Scenario 12 review hologram plates are 9-slice sprites
                    if (path.Contains("/Sc12/Sc12_Pane") || path.Contains("/Sc12/Sc12_Row") || path.Contains("/Sc12/Sc12_Pill"))
                    {
                        var border12 = path.Contains("Sc12_Pane") ? new Vector4(60f, 60f, 60f, 60f) : new Vector4(46f, 46f, 46f, 46f);
                        if (ti.spriteBorder != border12)
                        {
                            ti.spriteBorder = border12;
                            changed = true;
                        }
                    }

                    // client MCQ boxes (Scenarios 1-12): chamfered 9-slice plates
                    if (path.Contains("/McqUi/Mcq_Box"))
                    {
                        var borderM = new Vector4(60f, 36f, 60f, 36f);
                        if (ti.spriteBorder != borderM)
                        {
                            ti.spriteBorder = borderM;
                            changed = true;
                        }
                    }

                    var maxSize = path.EndsWith("FLOOR_Baked.png") ? 4096
                        : path.EndsWith("Background.png") || path.EndsWith("Chart.png") || path.Contains("/BanglaText/") ||
                          path.Contains("/Designer/")
                            ? 2048
                            : 1024;
                    if (ti.maxTextureSize != maxSize)
                    {
                        ti.maxTextureSize = maxSize;
                        changed = true;
                    }

                    if (path.Contains("/Env/") && (ti.anisoLevel != 4 || ti.filterMode != FilterMode.Trilinear))
                    {
                        ti.anisoLevel = 4;
                        ti.filterMode = FilterMode.Trilinear;
                        changed = true;
                    }

                    var wrap = path.EndsWith("SC02_Wall.png") || path.EndsWith("SC02_Floor.png") ||
                               path.EndsWith("SC03_Wall.png") || path.EndsWith("SC03_Floor.png") ||
                               path.EndsWith("GLOVE_Detail.png") || path.EndsWith("FX_ScanBeam.png")
                        ? TextureWrapMode.Repeat
                        : TextureWrapMode.Clamp;
                    if (!ti.alphaIsTransparency || !ti.mipmapEnabled || ti.wrapMode != wrap)
                    {
                        ti.alphaIsTransparency = true;
                        ti.mipmapEnabled = true;
                        ti.wrapMode = wrap;
                        changed = true;
                    }

                    if (changed)
                        ti.SaveAndReimport();
                }
            }
        }

        private static void ConfigureVoiceImport(string path)
        {
            var ai = AssetImporter.GetAtPath(path) as AudioImporter;
            if (ai == null)
                return;
            var s = ai.defaultSampleSettings;
            if (s.loadType == AudioClipLoadType.DecompressOnLoad && s.preloadAudioData && !ai.loadInBackground)
                return;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.preloadAudioData = true;
            ai.defaultSampleSettings = s;
            ai.loadInBackground = false;
            ai.SaveAndReimport();
        }

        /// <summary>ONE switch for the English font: true = Times New Roman (client 2026-11-18), false = the old Liberation Sans. Rebuild the scene after changing.</summary>
        public static bool EnglishFontTimes = true;

        private static void SetTmpDefaultFont(TMP_FontAsset f)
        {
            if (f == null || TMP_Settings.instance == null)
                return;
            var so = new SerializedObject(TMP_Settings.instance);
            var p = so.FindProperty("m_defaultFontAsset");
            if (p != null && p.objectReferenceValue != f)
            {
                p.objectReferenceValue = f;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(TMP_Settings.instance);
            }
        }

        private static PresentableArt BuildArtAsset()
        {
            var path = ArtRoot + "/PresentableArt.asset";
            var art = AssetDatabase.LoadAssetAtPath<PresentableArt>(path);
            if (art == null)
            {
                art = ScriptableObject.CreateInstance<PresentableArt>();
                AssetDatabase.CreateAsset(art, path);
            }

            Sprite G(string n) => LoadSprite("2D/Generated/" + n);
            Sprite B(string n) => LoadSprite("2D/BanglaText/" + n);
            Sprite D(string n) => LoadSprite("2D/Designer/" + n);
            AudioClip V(string n)
            {
                var p = "Assets/Art/Audio/VO/" + n;
                if (n != "VO_AssalamuAlaikum_bn.mp3")
                    ConfigureVoiceImport(p);
                return AssetDatabase.LoadAssetAtPath<AudioClip>(p);
            }

            art.ring = G("FX_Ring");
            art.ringDashed = G("FX_RingDashed");
            art.radialGlow = G("FX_RadialGlow");
            art.beam = G("FX_Beam");
            art.arrowDown = G("FX_ArrowDown");
            art.check = G("ICON_Check");
            art.cross = G("ICON_Cross");
            art.circle = G("ICON_Circle");
            art.dot = G("ICON_Dot");
            art.iconGhs = G("ICON_GHS");
            art.iconSds = G("ICON_SDS");
            art.roundedPanel = G("UI_RoundedPanel");
            art.roundedSolid = G("UI_RoundedSolid");
            art.softGlow = G("UI_SoftGlow");
            art.popupFrame = D("pop up screen");
            art.answerBox = D("answer box");
            art.pop02 = D("pop02");
            art.button = D("button");
            art.frameCorrect = D("Frame_Correct");
            art.frameWrong = D("Frame_Wrong");
            art.frameWide = D("Frame_Wide");
            art.optionBar = D("OptionBar");
            art.optionBarHot = D("OptionBarHot");
            // client MCQ design for Scenarios 1-12: false = the previous look (the new sprites are simply not given to the panels)
            art.mcqFrame = McqNewDesign ? LoadSprite("2D/McqUi/Mcq_Frame") : null;
            art.mcqBoxBlue = McqNewDesign ? LoadSprite("2D/McqUi/Mcq_BoxBlue") : null;
            art.mcqBoxGreen = McqNewDesign ? LoadSprite("2D/McqUi/Mcq_BoxGreen") : null;
            art.mcqBoxRed = McqNewDesign ? LoadSprite("2D/McqUi/Mcq_BoxRed") : null;
            art.mcqTick = McqNewDesign ? LoadSprite("2D/McqUi/Mcq_Tick") : null;
            art.mcqCross = McqNewDesign ? LoadSprite("2D/McqUi/Mcq_Cross") : null;
            art.popupFrameRed = G("UI_Red_PopupScreen");
            art.answerBoxRed = G("UI_Red_AnswerBox");
            art.buttonRed = G("UI_Red_Button");
            art.speaker = D("speaker button");
            art.thumbNoLabel = G("THUMB_Drum_NoLabel");
            art.labelFaded = D("Drum label/faded");
            art.labelMethanol = D("Drum label/Methanol");
            art.labelIsopropanol = D("Drum label/Isopropanol");
            art.sdsClipboard = D("SDS in Clipboard");
            art.sdsSc02 = LoadSprite("2D/Sc02/SDS_SC02");
            art.chartSc02 = LoadSprite("2D/Sc02/Chart");
            art.sdsSc03 = LoadSprite("2D/Sc03/SDS_SC03");
            art.sc03Label = LoadSprite("2D/Sc03/DrumLabel_SC03");
            art.scanFrame = G("FX_ScanFrame");
            art.ringThin = G("FX_RingThin");
            art.bnSalam = B("BN_Salam");
            art.bnWelcomeSub = B("BN_WelcomeSub");
            art.bnInstructionSub = B("BN_InstructionSub");
            art.bnInstructionPanel = B("BN_InstructionPanel");
            art.bnStandHere = B("BN_StandHere");
            art.standBadge = LoadSprite("2D/Env/UI_StandHere");
            art.bnCorrectSub = B("BN_CorrectSub");
            art.bnWrongSub = B("BN_WrongSub");
            art.bnClipboardHint = B("BN_ClipboardHint");
            art.bnZoomHint = B("BN_ZoomHint");
            art.bnNextZone = B("BN_NextZone");
            art.bnPickLabel = B("BN_PickLabel");
            art.bnWrongLabel = B("BN_WrongLabel");
            art.bnContinueHint = B("BN_ContinueHint");
            art.bnTouchDrum = B("BN_TouchDrum");
            art.bnCarrier = B("BN_Carrier");
            art.bnSc02Instruction = B("BN_Sc02Instruction");
            art.bnSc02InstructionPanel = B("BN_Sc02InstructionPanel");
            art.bnSc03InstructionPanel = B("BN_Sc03InstructionPanel");
            art.bnSc03Touch = B("BN_Sc03Touch");
            art.bnSc04InstructionPanel = B("BN_Sc04InstructionPanel");
            art.sdsSc04 = LoadSprite("2D/Sc04/SDS_SC04");
            art.bnSc05InstructionPanel = B("BN_Sc05InstructionPanel");
            art.sdsSc05 = LoadSprite("2D/Sc05/SDS_SC05");
            art.sdsSc06 = LoadSprite("2D/Sc06/SDS_SC06");
            art.sdsSc07 = LoadSprite("2D/Sc07/SDS_SC07");
            art.extIconExtinguisher = LoadSprite("2D/Sc07/Icon_Extinguisher");
            art.extIconFlammable = LoadSprite("2D/Sc07/Icon_Flammable");
            art.extBadgeBc = LoadSprite("2D/Sc07/Icon_Badge_BC");
            art.gloveCardGlove = LoadSprite("2D/Sc04/GloveCard_Glove");
            art.gloveCardMaterial = LoadSprite("2D/Sc04/GloveCard_Material");
            art.gloveCardRating = LoadSprite("2D/Sc04/GloveCard_Rating");
            art.gloveCardTime = LoadSprite("2D/Sc04/GloveCard_Time");
            art.gatePanel = LoadSprite("2D/Sc06/Gate_Panel");
            art.gateButton = LoadSprite("2D/Sc06/Gate_Button");
            art.gateButtonPrimary = LoadSprite("2D/Sc06/Gate_ButtonPrimary");
            art.bnSc06InstructionPanel = B("BN_Sc06InstructionPanel");
            art.bnSc07InstructionPanel = B("BN_Sc07InstructionPanel");
            art.bnSc06HoodHint = B("BN_Sc06HoodHint");
            art.bnSc06JugHint = B("BN_Sc06JugHint");
            art.bnSc06SashHint = B("BN_Sc06SashHint");
            art.bnSc06PourHint = B("BN_Sc06PourHint");
            art.bnSc06HoodWarn = B("BN_Sc06HoodWarn");
            art.sdsSc08 = LoadSprite("2D/Sc08/SDS_SC08");
            art.bnSc08InstructionPanel = B("BN_Sc08InstructionPanel");
            art.bnSc08PpeHint = B("BN_Sc08PpeHint");
            art.bnSc08TrayHint = B("BN_Sc08TrayHint");
            art.bnSc08SashHint = B("BN_Sc08SashHint");
            art.bnSc08MixHint = B("BN_Sc08MixHint");
            art.sdsSc09 = LoadSprite("2D/Sc09/SDS_SC09");
            art.holoSc09 = LoadSprite("2D/Sc09/Holo_EyeWash");
            art.holoSc09Bn = LoadSprite("2D/Sc09/Holo_EyeWash_bn");
            art.bnSc09InstructionPanel = B("BN_Sc09InstructionPanel");
            art.bnSc09SpillInstruction = B("BN_Sc09SpillInstruction");
            art.bnSc09FlaskHint = B("BN_Sc09FlaskHint");
            art.bnSc09WalkHint = B("BN_Sc09WalkHint");
            art.bnSc09PushHint = B("BN_Sc09PushHint");
            art.bnSc09FlushHint = B("BN_Sc09FlushHint");
            art.bnSc09RayInstructionPanel = B("BN_Sc09RayInstructionPanel");
            art.bnSc09RaySpill = B("BN_Sc09RaySpill");
            art.bnSc10RayInstructionPanel = B("BN_Sc10RayInstructionPanel");
            art.bnSc11RayInstructionPanel = B("BN_Sc11RayInstructionPanel");
            art.sdsSc11 = LoadSprite("2D/Sc11/SDS_SC11");
            art.minimapSc11 = LoadSprite("2D/Sc11/Minimap");
            art.bnSc11InstructionPanel = B("BN_Sc11InstructionPanel");
            art.iconSc11Siren = LoadSprite("2D/Sc11/Icon_Siren");
            art.iconSc11Call = LoadSprite("2D/Sc11/Icon_CallSupervisor");
            art.sdsSc12 = LoadSprite("2D/Sc12/Sc12_SdsClipboard");
            art.bnSc12InstructionPanel = B("BN_Sc12InstructionPanel");
            art.bnSc12RayInstructionPanel = B("BN_Sc12RayInstructionPanel");
            art.bnSc19RayInstructionPanel = B("BN_Sc19RayInstructionPanel");
            art.bnSc20RayInstructionPanel = B("BN_Sc20RayInstructionPanel");
            art.bnSc21RayInstructionPanel = B("BN_Sc21RayInstructionPanel");
            art.bnSc22RayInstructionPanel = B("BN_Sc22RayInstructionPanel");
            art.iconSc12Ppe = new[]
            {
                LoadSprite("2D/Sc12/Sc12_IconGoggles"), LoadSprite("2D/Sc12/Sc12_IconGloves"),
                LoadSprite("2D/Sc12/Sc12_IconMask"), LoadSprite("2D/Sc12/Sc12_IconApron")
            };
            art.operatorSc12 = LoadSprite("2D/Sc12/Sc12_OperatorHolo");
            art.uiSc12 = new[]
            {
                LoadSprite("2D/Sc12/Sc12_PaneGlass"), LoadSprite("2D/Sc12/Sc12_PaneDark"),
                LoadSprite("2D/Sc12/Sc12_Row"), LoadSprite("2D/Sc12/Sc12_Pill")
            };
            art.sdsSc10 = LoadSprite("2D/Sc10/SDS_SC10");
            art.iconSc10Contain = LoadSprite("2D/Sc10/Icon_Contain");
            art.iconSc10Neutralize = LoadSprite("2D/Sc10/Icon_Neutralize");
            art.iconSc10Absorb = LoadSprite("2D/Sc10/Icon_Absorb");
            art.iconSc10Clean = LoadSprite("2D/Sc10/Icon_Clean");
            art.iconSc10Dispose = LoadSprite("2D/Sc10/Icon_Dispose");
            art.bnSc10InstructionPanel = B("BN_Sc10InstructionPanel");
            art.bnSc10SdsHint = B("BN_Sc10SdsHint");
            art.bnSc10PpeHint = B("BN_Sc10PpeHint");
            art.bnSc10VentHint = B("BN_Sc10VentHint");
            art.bnSc10KitHint = B("BN_Sc10KitHint");
            art.bnSc10CollectHint = B("BN_Sc10CollectHint");
            art.bnSc10ContainHint = B("BN_Sc10ContainHint");
            art.bnSc10NeutralizeHint = B("BN_Sc10NeutralizeHint");
            art.bnSc10AbsorbHint = B("BN_Sc10AbsorbHint");
            art.bnSc10CleanHint = B("BN_Sc10CleanHint");
            art.bnSc10DisposeHint = B("BN_Sc10DisposeHint");
            art.bnSc06CapHint = B("BN_Sc06CapHint");
            art.holoPanel = LoadSprite("2D/Sc05/Holo_Panel");
            art.holoButton = LoadSprite("2D/Sc05/Holo_Button");
            art.holoButtonPrimary = LoadSprite("2D/Sc05/Holo_ButtonPrimary");
            art.glassPanel = LoadSprite("2D/Generated/Glass_Panel");   // Tools/generate_sc01_ui.py
            art.glassButton = LoadSprite("2D/Generated/Glass_Button");
            art.glassDivider = LoadSprite("2D/Generated/Glass_Divider");
            art.iconBack = LoadSprite("2D/Sc05/Icon_Back");
            art.iconNext = LoadSprite("2D/Sc05/Icon_Next");
            art.iconClose = LoadSprite("2D/Sc05/Icon_Close");
            art.iconSpeaker = LoadSprite("2D/Sc05/Icon_Speaker");
            // rail order now: surgical, N95, half-face; the icon files keep their old numbers (0 N95, 1 half-face, 2 surgical)
            var sc05IconFile = new[] { 2, 0, 1, 3 };
            art.maskIcons = new Sprite[4];
            for (var mi = 0; mi < 4; mi++)
                art.maskIcons[mi] = LoadSprite("2D/Sc05/MaskIcon_" + sc05IconFile[mi]);
            art.iconTouch = LoadSprite("2D/Env/ICON_Arrow");
            art.voSalam = V("VO_AssalamuAlaikum_bn.mp3");
            art.voInstruction = V("VO_SC01_Instruction_bn.mp3");
            art.voCorrect = V("VO_Correct_bn.mp3");
            art.voWrong = V("VO_Wrong_bn.mp3");
            // Not recorded yet: keep whatever is already in the slot (null) until the mp3 is dropped in.
            var pick = V("VO_PickLabel_bn.mp3");
            if (pick != null)
                art.voPickLabel = pick;
            var wrongLabel = V("VO_WrongLabel_bn.mp3");
            if (wrongLabel != null)
                art.voWrongLabel = wrongLabel;
            var touch = V("VO_TouchDrum_bn.mp3");
            if (touch != null)
                art.voTouchDrum = touch;
            var carrierVo = V("VO_Carrier_bn.mp3");
            if (carrierVo != null)
                art.voCarrier = carrierVo;
            var doneBn = V("VO_Sc01Complete_bn.mp3");
            if (doneBn != null)
                art.voSc01CompleteBn = doneBn;
            var doneEn = V("VO_Sc01Complete_en.mp3");
            if (doneEn != null)
                art.voSc01CompleteEn = doneEn;
            art.voSc01WrongNextBn = V("VO_Sc01WrongNext_bn.mp3") ?? art.voSc01WrongNextBn;
            art.voSc01WrongNextEn = V("VO_Sc01WrongNext_en.mp3") ?? art.voSc01WrongNextEn;
            art.voAnswerWrongSee = V("VO_AnswerWrongSee_bn.mp3") ?? art.voAnswerWrongSee;
            art.voSc02WrongNextBn = V("VO_Sc02WrongNext_bn.mp3") ?? art.voSc02WrongNextBn;
            art.voSc02WrongNextEn = V("VO_Sc02WrongNext_en.mp3") ?? art.voSc02WrongNextEn;
            art.voSc03WrongNextBn = V("VO_Sc03WrongNext_bn.mp3") ?? art.voSc03WrongNextBn;
            art.voSc03WrongNextEn = V("VO_Sc03WrongNext_en.mp3") ?? art.voSc03WrongNextEn;
            art.voWrongNextBn = new AudioClip[13];
            for (var wn = 4; wn <= 9; wn++)
                art.voWrongNextBn[wn] = V("VO_Sc0" + wn + "WrongNext_bn.mp3");
            art.voWrongNextBn[10] = V("VO_Sc10WrongNext_bn.mp3");
            art.voWrongNextBn[11] = V("VO_Sc11WrongNext_bn.mp3");
            art.voSc03Protocol = V("VO_Sc03Protocol_bn.mp3") ?? art.voSc03Protocol;
            var sc02Hint = V("VO_Sc02PlaceHint_bn.mp3");
            if (sc02Hint != null)
                art.voSc02PlaceHint = sc02Hint;
            art.voSc02Decision = V("VO_Sc02Decision_bn.mp3") ?? art.voSc02Decision;
            art.voSc02Inspect = V("VO_Sc02Inspect_bn.mp3") ?? art.voSc02Inspect;
            art.voSc02Pick = V("VO_Sc02Pick_bn.mp3") ?? art.voSc02Pick;
            art.voSc02Dest = V("VO_Sc02Dest_bn.mp3") ?? art.voSc02Dest;
            var sc02DoneBn = V("VO_Sc02Complete_bn.mp3");
            if (sc02DoneBn != null)
                art.voSc02CompleteBn = sc02DoneBn;
            var sc02DoneEn = V("VO_Sc02Complete_en.mp3");
            if (sc02DoneEn != null)
                art.voSc02CompleteEn = sc02DoneEn;
            var sc02Vo = V("VO_SC02_Instruction_bn.mp3");
            if (sc02Vo != null)
                art.voSc02Instruction = sc02Vo;
            var sc03Vo = V("VO_SC03_Instruction_bn.mp3");
            if (sc03Vo != null)
                art.voSc03Instruction = sc03Vo;
            var sc03Touch = V("VO_Sc03Touch_bn.mp3");
            if (sc03Touch != null)
                art.voSc03Touch = sc03Touch;
            var sc03Inspect = V("VO_Sc03Inspect_bn.mp3");
            if (sc03Inspect != null)
                art.voSc03Inspect = sc03Inspect;
            var sc03Wrong = V("VO_Sc03Wrong_bn.mp3");
            if (sc03Wrong != null)
                art.voSc03Wrong = sc03Wrong;
            var sc03DoneBn = V("VO_Sc03Complete_bn.mp3");
            if (sc03DoneBn != null)
                art.voSc03CompleteBn = sc03DoneBn;
            var sc03DoneEn = V("VO_Sc03Complete_en.mp3");
            if (sc03DoneEn != null)
                art.voSc03CompleteEn = sc03DoneEn;
            var sc04Vo = V("VO_SC04_Instruction_bn.mp3");
            if (sc04Vo != null)
                art.voSc04Instruction = sc04Vo;
            var sc04DoneBn = V("VO_Sc04Complete_bn.mp3");
            if (sc04DoneBn != null)
                art.voSc04CompleteBn = sc04DoneBn;
            var sc04DoneEn = V("VO_Sc04Complete_en.mp3");
            if (sc04DoneEn != null)
                art.voSc04CompleteEn = sc04DoneEn;
            art.voSc04Glove = new AudioClip[3];
            for (var gi = 0; gi < 3; gi++)
                art.voSc04Glove[gi] = V("VO_Sc04Glove" + gi + "_bn.mp3");
            art.voSc04Gate = V("VO_Sc04Gate_bn.mp3");
            art.voSc05Gate = V("VO_Sc05Gate_bn.mp3");
            var sc05Vo = V("VO_SC05_Instruction_bn.mp3");
            if (sc05Vo != null)
                art.voSc05Instruction = sc05Vo;
            art.voSc05Mask = new AudioClip[4]; // same order: the clip files keep their old numbers (0 N95, 1 half-face, 2 surgical)
            var sc05VoFile = new[] { 2, 0, 1, 3 };
            for (var mi = 0; mi < 4; mi++)
                art.voSc05Mask[mi] = V("VO_Sc05Mask" + sc05VoFile[mi] + "_bn.mp3");
            var sc05DoneBn = V("VO_Sc05Complete_bn.mp3");
            if (sc05DoneBn != null)
                art.voSc05CompleteBn = sc05DoneBn;
            var sc05DoneEn = V("VO_Sc05Complete_en.mp3");
            if (sc05DoneEn != null)
                art.voSc05CompleteEn = sc05DoneEn;
            AudioClip Keep(string file, AudioClip current)
            {
                var c = V(file);
                return c != null ? c : current;
            }

            art.voSc06Instruction = Keep("VO_SC06_Instruction_bn.mp3", art.voSc06Instruction);
            art.voSc06Hood = Keep("VO_Sc06Hood_bn.mp3", art.voSc06Hood);
            art.voSc06HoodOn = Keep("VO_Sc06HoodOn_bn.mp3", art.voSc06HoodOn);
            art.voSc06HoodWarn = Keep("VO_Sc06HoodWarn_bn.mp3", art.voSc06HoodWarn);
            art.voSc06Jug = Keep("VO_Sc06Jug_bn.mp3", art.voSc06Jug);
            art.voSc06Cap = Keep("VO_Sc06Cap_bn.mp3", art.voSc06Cap);
            art.voSc06Sash = Keep("VO_Sc06Sash_bn.mp3", art.voSc06Sash);
            art.voSc06Pour = Keep("VO_Sc06Pour_bn.mp3", art.voSc06Pour);
            art.voSc06Gate = Keep("VO_Sc06Gate_bn.mp3", art.voSc06Gate);
            art.voSc06AutoHood = V("VO_Sc06AutoHood_bn.mp3");
            art.voSc06AutoFan = V("VO_Sc06AutoFan_bn.mp3");
            art.voSc06AutoMove = V("VO_Sc06AutoMove_bn.mp3");
            art.voSc06AutoPour = V("VO_Sc06AutoPour_bn.mp3");
            art.voSc06CompleteBn = Keep("VO_Sc06Complete_bn.mp3", art.voSc06CompleteBn);
            art.voSc06CompleteEn = Keep("VO_Sc06Complete_en.mp3", art.voSc06CompleteEn);
            art.voSc07Instruction = Keep("VO_SC07_Instruction_bn.mp3", art.voSc07Instruction);
            if (art.voSc07Ext == null || art.voSc07Ext.Length != 3)
                art.voSc07Ext = new AudioClip[3];
            for (var ei = 0; ei < 3; ei++)
                art.voSc07Ext[ei] = Keep("VO_Sc07Ext" + ei + "_bn.mp3", art.voSc07Ext[ei]);
            art.voSc07Gate = Keep("VO_Sc07Gate_bn.mp3", art.voSc07Gate);
            art.voSc07Hero = Keep("VO_Sc07Hero_bn.mp3", art.voSc07Hero);
            art.voSc07CompleteBn = Keep("VO_Sc07Complete_bn.mp3", art.voSc07CompleteBn);
            art.voSc07CompleteEn = Keep("VO_Sc07Complete_en.mp3", art.voSc07CompleteEn);
            art.voSc08Instruction = Keep("VO_SC08_Instruction_bn.mp3", art.voSc08Instruction);
            art.voSc08Ppe = Keep("VO_Sc08Ppe_bn.mp3", art.voSc08Ppe);
            art.voSc08PpeDone = Keep("VO_Sc08PpeDone_bn.mp3", art.voSc08PpeDone);
            art.voSc08Hood = Keep("VO_Sc08Hood_bn.mp3", art.voSc08Hood);
            art.voSc08HoodOn = Keep("VO_Sc08HoodOn_bn.mp3", art.voSc08HoodOn);
            art.voSc08Sash = Keep("VO_Sc08Sash_bn.mp3", art.voSc08Sash);
            art.voSc08HoodWarn = Keep("VO_Sc08HoodWarn_bn.mp3", art.voSc08HoodWarn);
            art.voSc08Mix = Keep("VO_Sc08Mix_bn.mp3", art.voSc08Mix);
            art.voSc08Gate = Keep("VO_Sc08Gate_bn.mp3", art.voSc08Gate);
            art.voSc08AutoPpe = V("VO_Sc08AutoPpe_bn.mp3");
            art.voSc08AutoWater = V("VO_Sc08AutoWater_bn.mp3");
            art.voSc08AutoAcid = V("VO_Sc08AutoAcid_bn.mp3");
            art.voSc08GatePrev = V("VO_Sc08GatePrev_bn.mp3");
            art.voSc08CompleteBn = Keep("VO_Sc08Complete_bn.mp3", art.voSc08CompleteBn);
            art.voSc08CompleteEn = Keep("VO_Sc08Complete_en.mp3", art.voSc08CompleteEn);
            art.voSc09Instruction = Keep("VO_SC09_Instruction_bn.mp3", art.voSc09Instruction);
            art.voSc09Flask = Keep("VO_Sc09Flask_bn.mp3", art.voSc09Flask);
            art.voSc09Spill = Keep("VO_Sc09Spill_bn.mp3", art.voSc09Spill);
            art.voSc09Sds = Keep("VO_Sc09Sds_bn.mp3", art.voSc09Sds);
            art.voSc09Walk = Keep("VO_Sc09Walk_bn.mp3", art.voSc09Walk);
            art.voSc09Push = Keep("VO_Sc09Push_bn.mp3", art.voSc09Push);
            art.voSc09Flush = Keep("VO_Sc09Flush_bn.mp3", art.voSc09Flush);
            art.voSc09Gate = Keep("VO_Sc09Gate_bn.mp3", art.voSc09Gate);
            art.voSc09CompleteBn = Keep("VO_Sc09Complete_bn.mp3", art.voSc09CompleteBn);
            art.voSc09CompleteEn = Keep("VO_Sc09Complete_en.mp3", art.voSc09CompleteEn);
            art.voSc09RayInstruction = V("VO_Sc09RayInstruction_bn.mp3");
            art.voSc09RaySpill = V("VO_Sc09RaySpill_bn.mp3");
            art.voSc09RayWalk = V("VO_Sc09RayWalk_bn.mp3");
            art.voSc09RayPush = V("VO_Sc09RayPush_bn.mp3");
            art.voSc09RayBack = V("VO_Sc09RayBack_bn.mp3");
            art.voSc09RayGate = V("VO_Sc09RayGate_bn.mp3");
            art.voSc11RayInstruction = V("VO_Sc11RayInstruction_bn.mp3");
            art.voSc11RayAlarm = V("VO_Sc11RayAlarm_bn.mp3");
            art.voSc11RayEvacuate = V("VO_Sc11RayEvacuate_bn.mp3");
            art.voSc11RayCall = V("VO_Sc11RayCall_bn.mp3");
            art.voSc10RayInstruction = V("VO_Sc10RayInstruction_bn.mp3");
            art.voSc10RayLook = V("VO_Sc10RayLook_bn.mp3");
            art.voSc10RayPpe = V("VO_Sc10RayPpe_bn.mp3");
            art.voSc10RayKit = V("VO_Sc10RayKit_bn.mp3");
            art.voSc10RayContain = V("VO_Sc10RayContain_bn.mp3");
            art.voSc10RayNeutralize = V("VO_Sc10RayNeutralize_bn.mp3");
            art.voSc10RayAbsorb = V("VO_Sc10RayAbsorb_bn.mp3");
            art.voSc10RayClean = V("VO_Sc10RayClean_bn.mp3");
            art.voSc10RayDispose = V("VO_Sc10RayDispose_bn.mp3");
            art.voSc10RayGate = V("VO_Sc10RayGate_bn.mp3");
            art.voSc10Instruction = Keep("VO_SC10_Instruction_bn.mp3", art.voSc10Instruction);
            art.voSc10Sds = Keep("VO_Sc10Sds_bn.mp3", art.voSc10Sds);
            art.voSc10Ppe = Keep("VO_Sc10Ppe_bn.mp3", art.voSc10Ppe);
            art.voSc10Vent = Keep("VO_Sc10Vent_bn.mp3", art.voSc10Vent);
            art.voSc10Kit = Keep("VO_Sc10Kit_bn.mp3", art.voSc10Kit);
            art.voSc10Collect = Keep("VO_Sc10Collect_bn.mp3", art.voSc10Collect);
            art.voSc10Contain = Keep("VO_Sc10Contain_bn.mp3", art.voSc10Contain);
            art.voSc10Neutralize = Keep("VO_Sc10Neutralize_bn.mp3", art.voSc10Neutralize);
            art.voSc10Absorb = Keep("VO_Sc10Absorb_bn.mp3", art.voSc10Absorb);
            art.voSc10Clean = Keep("VO_Sc10Clean_bn.mp3", art.voSc10Clean);
            art.voSc10Dispose = Keep("VO_Sc10Dispose_bn.mp3", art.voSc10Dispose);
            art.voSc10Gate = Keep("VO_Sc10Gate_bn.mp3", art.voSc10Gate);
            art.voSc10CompleteBn = Keep("VO_Sc10Complete_bn.mp3", art.voSc10CompleteBn);
            art.voSc10CompleteEn = Keep("VO_Sc10Complete_en.mp3", art.voSc10CompleteEn);
            art.voSc11Instruction = Keep("VO_SC11_Instruction_bn.mp3", art.voSc11Instruction);
            art.voSc11Sds = Keep("VO_Sc11Sds_bn.mp3", art.voSc11Sds);
            art.voSc11Alarm = Keep("VO_Sc11Alarm_bn.mp3", art.voSc11Alarm);
            art.voSc11Evacuate = Keep("VO_Sc11Evacuate_bn.mp3", art.voSc11Evacuate);
            art.voSc11Call = Keep("VO_Sc11Call_bn.mp3", art.voSc11Call);
            art.voSc11RadioPlayer3 = Keep("VO_Sc11RadioPlayer3_bn.mp3", art.voSc11RadioPlayer3);
            art.voSc11RadioPlayer1 = Keep("VO_Sc11RadioPlayer1_bn.mp3", art.voSc11RadioPlayer1);
            art.voSc11RadioReply1 = Keep("VO_Sc11RadioReply1_bn.mp3", art.voSc11RadioReply1);
            art.voSc11RadioPlayer = Keep("VO_Sc11RadioPlayer_bn.mp3", art.voSc11RadioPlayer);
            art.voSc11RadioReply = Keep("VO_Sc11RadioReply_bn.mp3", art.voSc11RadioReply);
            art.voSc11Gate = Keep("VO_Sc11Gate_bn.mp3", art.voSc11Gate);
            art.voSc11CompleteBn = Keep("VO_Sc11Complete_bn.mp3", art.voSc11CompleteBn);
            art.voSc11CompleteEn = Keep("VO_Sc11Complete_en.mp3", art.voSc11CompleteEn);
            art.voSc12Instruction = Keep("VO_SC12_Instruction_bn.mp3", art.voSc12Instruction);
            art.voSc12RayInstruction = V("VO_Sc12RayInstruction_bn.mp3");
            art.voSc12Sds = Keep("VO_Sc12Sds_bn.mp3", art.voSc12Sds);
            art.voSc12Stand = Keep("VO_Sc12Stand_bn.mp3", art.voSc12Stand);
            for (var pi = 0; pi < 4; pi++)
                art.voSc12Pick[pi] = Keep("VO_Sc12Pick" + pi + "_bn.mp3", art.voSc12Pick[pi]);
            art.voSc12Right = Keep("VO_Sc12Right_bn.mp3", art.voSc12Right);
            art.voSc12Wrong = Keep("VO_Sc12Wrong_bn.mp3", art.voSc12Wrong);
            art.voSc12Review = Keep("VO_Sc12Review_bn.mp3", art.voSc12Review);
            art.voSc12Gate = Keep("VO_Sc12Gate_bn.mp3", art.voSc12Gate);
            art.voSc12CompleteBn = Keep("VO_Sc12Complete_bn.mp3", art.voSc12CompleteBn);
            art.voSc12CompleteEn = Keep("VO_Sc12Complete_en.mp3", art.voSc12CompleteEn);
            var cont = V("VO_ContinueHint_bn.mp3");
            if (cont != null)
                art.voContinueHint = cont;
            if (art.voPickLabel == null)
                Debug.LogWarning("[Presentable] VO_PickLabel_bn.mp3 is missing - AudioClip slot left empty.");
            if (art.voWrongLabel == null)
                Debug.LogWarning("[Presentable] VO_WrongLabel_bn.mp3 is missing - AudioClip slot left empty.");
            AssignSc01TrialClips(art);
            AssignArtistClips(art);

            foreach (var guid in AssetDatabase.FindAssets("LiberationSans SDF t:TMP_FontAsset"))
            {
                var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (f != null && f.name == "LiberationSans SDF")
                    art.englishFont = f;
            }

            if (art.englishFont == null)
                art.englishFont = TMP_Settings.defaultFontAsset;

            // client 2026-11-18: English text in Times New Roman everywhere. ONE switch: false = the old Liberation Sans.
            if (EnglishFontTimes)
            {
                var times = PresentableFontTool.Load();
                if (times != null)
                {
                    art.englishFont = times;
                    SetTmpDefaultFont(times);
                }
                else
                {
                    Debug.LogWarning("[Presentable] Times New Roman asset missing - run menu Create Times New Roman font. Keeping Liberation Sans.");
                }
            }
            else
            {
                SetTmpDefaultFont(art.englishFont);
            }

            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            return art;
        }

        private static Sprite LoadSprite(string rel)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + "/" + rel + ".png");
            if (s == null)
                Debug.LogWarning("[Presentable] Missing sprite " + rel);
            return s;
        }

        private static Material Mat(string name, Color color, float smooth = 0.3f, float metal = 0f,
            Texture tex = null, Color? emission = null, bool unlit = false, bool alphaClip = false)
        {
            if (Mats.TryGetValue(name, out var cached))
                return cached;

            var path = GenDir + "/M_" + name + ".mat";
            var shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else
            {
                m.shader = shader;
            }

            m.SetColor("_BaseColor", color);
            if (tex != null)
                m.SetTexture("_BaseMap", tex);
            if (!unlit)
            {
                m.SetFloat("_Smoothness", smooth);
                m.SetFloat("_Metallic", metal);
            }

            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }

            if (alphaClip)
            {
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.35f);
                m.EnableKeyword("_ALPHATEST_ON");
            }

            EditorUtility.SetDirty(m);
            Mats[name] = m;
            return m;
        }

        // ---------------------------------------------------------------- environment

        private static void SetupLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.82f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.65f, 0.68f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.3f, 0.3f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.7f, 0.74f, 0.78f);
            RenderSettings.fogStartDistance = 14f;
            RenderSettings.fogEndDistance = 48f;

            var sun = new GameObject("Directional Light");
            var l = sun.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = new Color(1f, 0.96f, 0.9f);
            l.intensity = 1.15f;
            l.shadows = LightShadows.None;
            l.shadowStrength = 0.6f;
            sun.transform.rotation = Quaternion.Euler(58f, -28f, 0f);
        }

        private static void BuildShell(Transform env)
        {
            var concrete = Mat("Concrete", new Color(0.62f, 0.63f, 0.64f), 0.28f);
            var wall = Mat("WallPanel", new Color(0.46f, 0.5f, 0.55f), 0.25f, 0.3f);
            var roof = Mat("Roof", new Color(0.28f, 0.3f, 0.33f), 0.2f, 0.4f);
            var skylight = Mat("Skylight", new Color(1f, 1f, 0.95f), 0f, 0f, null, null, true);
            var steel = Mat("SteelBeam", new Color(0.35f, 0.38f, 0.42f), 0.45f, 0.7f);

            var floor = Box("Floor", env, new Vector3(0f, -0.05f, 1f), new Vector3(14f, 0.1f, 30f), concrete);
            floor.AddComponent<TeleportationArea>();

            Box("Wall_Left", env, new Vector3(-7.05f, 3.75f, 1f), new Vector3(0.1f, 7.5f, 30f), wall);
            Box("Wall_Right", env, new Vector3(7.05f, 3.75f, 1f), new Vector3(0.1f, 7.5f, 30f), wall);
            Box("Wall_Back", env, new Vector3(0f, 3.75f, -14.05f), new Vector3(14f, 7.5f, 0.1f), wall);
            Box("Wall_Far", env, new Vector3(0f, 3.75f, 16.05f), new Vector3(14f, 7.5f, 0.1f), wall);
            Box("Roof", env, new Vector3(0f, 7.55f, 1f), new Vector3(14.2f, 0.1f, 30.2f), roof);

            for (var z = -12f; z <= 14f; z += 4f)
            {
                Box("Skylight", env, new Vector3(-3f, 7.48f, z), new Vector3(2.2f, 0.04f, 2.6f), skylight);
                Box("Skylight", env, new Vector3(3f, 7.48f, z), new Vector3(2.2f, 0.04f, 2.6f), skylight);
                Box("RoofBeam", env, new Vector3(0f, 7.2f, z + 2f), new Vector3(14f, 0.25f, 0.18f), steel);
            }

            BuildCeilingFans(env);

            var muralTex = AssetDatabase.LoadAssetAtPath<Texture2D>(DesignerDir + "/Background.png");
            var mural = GameObject.CreatePrimitive(PrimitiveType.Quad);
            mural.name = "Mural_Warehouse";
            mural.transform.SetParent(env);
            mural.transform.position = new Vector3(0f, 3.75f, 15.98f);
            mural.transform.localScale = new Vector3(13.3f, 7.5f, 1f);
            Object.DestroyImmediate(mural.GetComponent<Collider>());
            mural.GetComponent<MeshRenderer>().sharedMaterial =
                Mat("Mural", new Color(0.92f, 0.92f, 0.92f), 0f, 0f, muralTex, null, true);
        }

        // The whole floor (polished concrete, joints, scuffs, light reflections and the worn yellow safety
        // paint) is baked into one texture by Tools/generate_floor.py and laid over the collision floor.
        private static void BuildFloorMarkings(Transform env)
        {
            // The grey collision box ("Floor") has its top at y = 0 and the baked quad lies 4 mm above it over the same 14 x 30 m.
            // Two surfaces that close shimmer against each other in the headset (z-fighting, "waves"). The box keeps its collider
            // (teleport, standing) but is no longer drawn: the baked quad is the only visible floor.
            var floorBox = env.Find("Floor");
            if (floorBox != null && floorBox.TryGetComponent<MeshRenderer>(out var floorRenderer))
                floorRenderer.enabled = false;
            var mat = Mat("FloorBaked", Color.white, 0.86f, 0f, EnvTex("FLOOR_Baked")); // polished, reflects the racks
            QuadObj("Floor_Baked", env, new Vector3(0f, 0.004f, 1f), new Vector3(90f, 0f, 0f), new Vector2(14f, 30f),
                mat);
        }

        // Baked box-projected reflection probe for the warehouse (SC01 only: the volume covers just this hall).
        private static void Sc01BakeProbe(Transform env)
        {
            try
            {
                var go = new GameObject("Sc01ReflectionProbe");
                go.transform.SetParent(env, false);
                go.transform.position = new Vector3(0f, 2.2f, 2.5f);
                var probe = go.AddComponent<ReflectionProbe>();
                probe.mode = ReflectionProbeMode.Baked;
                probe.resolution = 256;
                probe.size = Sc01UseReferenceHall ? new Vector3(8.6f, 7.4f, 24.8f) : new Vector3(13.8f, 7.2f, 29.6f);
                probe.center = Sc01UseReferenceHall ? new Vector3(0f, 1.3f, 1f) : new Vector3(0f, 1.2f, -1.5f);
                probe.boxProjection = true;
                probe.intensity = 1f;
                probe.importance = 1;
                var path = GenDir + "/Sc01Probe.exr";
                if (UnityEditor.Lightmapping.BakeReflectionProbe(probe, path))
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    probe.bakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(path);
                }
                else
                {
                    Debug.LogWarning("[SC01] reflection probe bake failed, the hall uses the default reflections");
                    Object.DestroyImmediate(go);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[SC01] reflection probe skipped: " + e.Message);
            }
        }

        // ---------------------------------------------------------------- racks / dressing

        private const float RackX = 4.3f;
        private const float RackStartZ = 1.8f;
        private const float BayLen = 2.6f;
        private const int RackBays = 2;

        private static void MarkStatic(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
        }

        // Light 12-sided drum (side + lid): ~36 triangles, so hundreds of rack drums stay cheap on Quest.
        private static Mesh LowPolyDrumMesh()
        {
            var path = GenDir + "/Mesh_LowPolyDrum.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = "LowPolyDrum" };
                AssetDatabase.CreateAsset(mesh, path);
            }

            const int seg = 12;
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (var i = 0; i <= seg; i++)
            {
                var a = i / (float)seg * Mathf.PI * 2f;
                var n = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                verts.Add(n * 0.5f + Vector3.down * 0.5f);
                verts.Add(n * 0.5f + Vector3.up * 0.5f);
                norms.Add(n);
                norms.Add(n);
                uvs.Add(new Vector2(i / (float)seg, 0f));
                uvs.Add(new Vector2(i / (float)seg, 1f));
            }

            for (var i = 0; i < seg; i++)
            {
                var b = i * 2;
                tris.AddRange(new[] { b, b + 1, b + 3, b, b + 3, b + 2 });
            }

            var capStart = verts.Count;
            verts.Add(Vector3.up * 0.5f);
            norms.Add(Vector3.up);
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (var i = 0; i <= seg; i++)
            {
                var a = i / (float)seg * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * 0.5f, 0.5f, Mathf.Sin(a) * 0.5f));
                norms.Add(Vector3.up);
                uvs.Add(new Vector2(0.5f, 0.5f));
            }

            for (var i = 0; i < seg; i++)
                tris.AddRange(new[] { capStart, capStart + 2 + i, capStart + 1 + i });

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static GameObject MeshObj(string name, Transform parent, Mesh mesh, Vector3 pos, Vector3 scale,
            Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        private static Material MatAlpha(string name, Texture tex, Color color, bool additive)
        {
            if (Mats.TryGetValue(name, out var cached))
                return cached;

            var path = GenDir + "/M_" + name + ".mat";
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else
            {
                m.shader = shader;
            }

            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetColor("_BaseColor", color);
            if (tex != null)
                m.SetTexture("_BaseMap", tex);
            EditorUtility.SetDirty(m);
            Mats[name] = m;
            return m;
        }

        private static GameObject QuadObj(string name, Transform parent, Vector3 pos, Vector3 euler, Vector2 size,
            Material mat)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            q.transform.SetParent(parent, false);
            q.transform.localPosition = pos;
            q.transform.localRotation = Quaternion.Euler(euler);
            q.transform.localScale = new Vector3(size.x, size.y, 1f);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return q;
        }

        private static Texture2D EnvTex(string n) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>(ArtRoot + "/2D/Env/" + n + ".png");

        private static Mesh LoadObjMesh(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (o is Mesh m)
                    return m;
            }

            Debug.LogError("[Presentable] No mesh in " + path);
            return null;
        }

        private static int SolidLayer;

        private static int EnsureLayer(string layerName)
        {
            var idx = LayerMask.NameToLayer(layerName);
            if (idx >= 0)
                return idx;
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tm.FindProperty("layers");
            for (var i = 8; i < layers.arraySize; i++)
            {
                var p = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(p.stringValue))
                {
                    p.stringValue = layerName;
                    tm.ApplyModifiedProperties();
                    return i;
                }
            }

            return 0;
        }

        private static void AddSolidBox(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.layer = SolidLayer;
            go.AddComponent<BoxCollider>().size = size;
        }

        // Detailed 12-sided drum revolved from a profile: chime rims, two rolling hoops, recessed lid (~360 tris).
        private static Mesh RealisticDrumMesh()
        {
            var path = GenDir + "/Mesh_RealisticDrum_v2.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = "RealisticDrum" };
                AssetDatabase.CreateAsset(mesh, path);
            }

            // steel drum: rolled bottom chime, two bevelled rolling hoops, rolled top chime with a seam ridge, recessed lid with a lid ring
            var profile = new[]
            {
                new Vector2(0.44f, -0.5f), new Vector2(0.485f, -0.495f), new Vector2(0.502f, -0.475f), new Vector2(0.502f, -0.445f),
                new Vector2(0.488f, -0.425f), new Vector2(0.488f, -0.2f), new Vector2(0.497f, -0.188f), new Vector2(0.508f, -0.178f),
                new Vector2(0.508f, -0.158f), new Vector2(0.497f, -0.148f), new Vector2(0.488f, -0.138f), new Vector2(0.488f, 0.138f),
                new Vector2(0.497f, 0.148f), new Vector2(0.508f, 0.158f), new Vector2(0.508f, 0.178f), new Vector2(0.497f, 0.188f),
                new Vector2(0.488f, 0.2f), new Vector2(0.488f, 0.425f), new Vector2(0.502f, 0.445f), new Vector2(0.502f, 0.475f),
                new Vector2(0.485f, 0.495f), new Vector2(0.455f, 0.5f), new Vector2(0.44f, 0.488f), new Vector2(0.43f, 0.47f),
                new Vector2(0.415f, 0.468f), new Vector2(0.41f, 0.482f), new Vector2(0.39f, 0.482f), new Vector2(0.38f, 0.466f),
                new Vector2(0.36f, 0.466f), new Vector2(0f, 0.466f)
            };
            const int seg = 28;
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (var p = 0; p < profile.Length; p++)
            {
                var prev = profile[Mathf.Max(p - 1, 0)];
                var next = profile[Mathf.Min(p + 1, profile.Length - 1)];
                var t = next - prev;
                var n2 = new Vector2(t.y, -t.x).normalized;
                if (p == profile.Length - 1)
                    n2 = new Vector2(0f, 1f);
                for (var i = 0; i <= seg; i++)
                {
                    var a = i / (float)seg * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    verts.Add(dir * profile[p].x + Vector3.up * profile[p].y);
                    norms.Add((dir * n2.x + Vector3.up * n2.y).normalized);
                    uvs.Add(new Vector2(i / (float)seg, profile[p].y + 0.5f));
                }
            }

            const int w = seg + 1;
            for (var p = 0; p < profile.Length - 1; p++)
            {
                for (var i = 0; i < seg; i++)
                {
                    var a = p * w + i;
                    tris.AddRange(new[] { a, a + w, a + w + 1, a, a + w + 1, a + 1 });
                }
            }

            // two bungs on the lid (threaded plug + raised rim)
            void Bung(float cx, float cz, float r, float h)
            {
                const int bs = 14;
                var baseIdx = verts.Count;
                var cy = 0.466f;
                for (var ring = 0; ring < 3; ring++)
                {
                    var rr = ring == 0 ? r : ring == 1 ? r * 0.9f : 0f;
                    var yy = ring == 0 ? cy : cy + h;
                    for (var i = 0; i <= bs; i++)
                    {
                        var a = i / (float)bs * Mathf.PI * 2f;
                        var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        verts.Add(new Vector3(cx, yy, cz) + d * rr);
                        norms.Add(ring == 2 ? Vector3.up : (d * 0.8f + Vector3.up * 0.2f).normalized);
                        uvs.Add(new Vector2(i / (float)bs, 0.97f));
                    }
                }

                for (var ring = 0; ring < 2; ring++)
                {
                    for (var i = 0; i < bs; i++)
                    {
                        var a = baseIdx + ring * (bs + 1) + i;
                        tris.AddRange(new[] { a, a + bs + 1, a + bs + 2, a, a + bs + 2, a + 1 });
                    }
                }
            }

            Bung(0.2f, 0.12f, 0.06f, 0.028f);
            Bung(-0.16f, -0.2f, 0.04f, 0.022f);

            mesh.Clear();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static void Brace(Transform parent, Vector3 a, Vector3 b, float thickness, Material mat)
        {
            var go = Prim("Brace", PrimitiveType.Cube, parent, (a + b) * 0.5f, new Vector3(thickness, thickness, (b - a).magnitude), mat);
            go.transform.localRotation = Quaternion.LookRotation((b - a).normalized);
        }

        // Two aisles of racks: perforated blue posts every bay with rear cross-bracing, orange beams (from the
        // designer shelf model) and every shelf loaded with detailed blue / red drums, some with GHS stickers.
        private static void BuildSideRacks(Transform env)
        {
            var racks = new GameObject("Racks").transform;
            racks.SetParent(env, false);
            var rackOrange = Mat("RackBeam", new Color(0.95f, 0.4f, 0.05f), 0.4f, 0.3f);
            var postMat = Mat("RackPost", Color.white, 0.4f, 0.4f, EnvTex("RACK_Upright"));
            var braceMat = Mat("RackBrace", new Color(0.07f, 0.2f, 0.55f), 0.4f, 0.4f);
            var wood = Mat("PalletWood", new Color(0.62f, 0.45f, 0.26f), 0.15f);
            var detail = EnvTex("DRUM_Detail");
            var blues = new[]
            {
                Mat("DrumBlueA", new Color(0.05f, 0.23f, 0.66f), 0.55f, 0.45f, detail),
                Mat("DrumBlueB", new Color(0.07f, 0.28f, 0.72f), 0.55f, 0.45f, detail),
                Mat("DrumBlueC", new Color(0.04f, 0.18f, 0.52f), 0.5f, 0.45f, detail)
            };
            var reds = new[]
            {
                Mat("DrumRedA", new Color(0.78f, 0.09f, 0.06f), 0.55f, 0.45f, detail),
                Mat("DrumRedB", new Color(0.62f, 0.07f, 0.05f), 0.5f, 0.45f, detail)
            };
            var others = new[]
            {
                Mat("DrumYellow", new Color(0.85f, 0.65f, 0.05f), 0.5f, 0.4f, detail),
                Mat("DrumGrey", new Color(0.55f, 0.57f, 0.6f), 0.5f, 0.5f, detail)
            };
            var drum = RealisticDrumMesh();
            var beamMesh = LoadObjMesh(ArtRoot + "/3D/ShelfLite_Beams.obj");

            var labelMats = new[]
            {
                LabelMat("RackLabel_Faded", "faded"), LabelMat("RackLabel_Methanol", "Methanol"),
                LabelMat("RackLabel_Isopropanol", "Isopropanol"), LabelMat("RackLabel_Methanol2", "Methanol"),
                LabelMat("RackLabel_Isopropanol2", "Isopropanol")
            };

            const float stretch = 1.75f;
            const float modelLength = 2.92f;
            const float surface = 0.135f; // top of the shelf's bottom beam (measured on the hero rack)
            var rackLen = modelLength * stretch;
            var runLen = rackLen * RackBays;
            var postStep = rackLen / 4f;

            Material PickDrum(System.Random r)
            {
                var v = r.NextDouble();
                if (v < 0.25)
                    return reds[r.Next(reds.Length)];
                if (v < 0.31)
                    return others[r.Next(others.Length)];
                return blues[r.Next(blues.Length)];
            }

            foreach (var side in new[] { -1f, 1f })
            {
                var x = side * RackX;
                var rnd = new System.Random(side < 0f ? 7 : 19);

                // posts every bay (front + rear), rear cross-braces between the shelves
                for (var k = 0; k <= RackBays * 4; k++)
                {
                    var z = RackStartZ + k * postStep;
                    foreach (var dx in new[] { -0.37f, 0.37f })
                        Prim("Post", PrimitiveType.Cube, racks, new Vector3(x + dx, 1.975f, z), new Vector3(0.08f, 3.95f, 0.08f), postMat);
                }

                for (var k = 0; k < RackBays * 4; k++)
                {
                    var za = RackStartZ + k * postStep;
                    var zb = za + postStep;
                    for (var level = 0; level < 2; level++)
                    {
                        var y0 = surface + level * 1.4f + 0.1f;
                        var y1 = y0 + 1.2f;
                        var even = (k + level) % 2 == 0;
                        Brace(racks, new Vector3(x + side * 0.37f, y0, even ? za : zb),
                            new Vector3(x + side * 0.37f, y1, even ? zb : za), 0.03f, braceMat);
                    }
                }

                // orange beams (designer model, front + rear, stretched along the aisle)
                for (var n = 0; n < RackBays; n++)
                {
                    var zc = RackStartZ + rackLen * (n + 0.5f);
                    var holder = new GameObject("RackBeams").transform;
                    holder.SetParent(racks, false);
                    holder.SetPositionAndRotation(new Vector3(x, 0f, zc), Quaternion.Euler(0f, 90f, 0f));
                    holder.localScale = new Vector3(stretch, 1f, 1f);
                    MeshObj("Beams", holder, beamMesh, Vector3.zero, Vector3.one, rackOrange);

                    for (var level = 0; level < 3; level++)
                    {
                        var y = surface + level * 1.4f;
                        Prim("Pallet", PrimitiveType.Cube, racks, new Vector3(x, y + 0.06f, zc),
                            new Vector3(0.7f, 0.12f, rackLen - 0.2f), wood);
                        const int count = 8;
                        for (var k = 0; k < count; k++)
                        {
                            if (rnd.NextDouble() < 0.04)
                                continue;
                            var along = (k - (count - 1) * 0.5f) * ((rackLen - 0.5f) / count);
                            var dpos = new Vector3(x + ((float)rnd.NextDouble() - 0.5f) * 0.03f, y + 0.12f + 0.44f,
                                zc + along + ((float)rnd.NextDouble() - 0.5f) * 0.03f);
                            var go = MeshObj("Drum", racks, drum, dpos, new Vector3(0.58f, 0.88f, 0.58f), PickDrum(rnd));
                            go.transform.localRotation = Quaternion.Euler(((float)rnd.NextDouble() - 0.5f) * 2f,
                                (float)rnd.NextDouble() * 360f, ((float)rnd.NextDouble() - 0.5f) * 2f);
                            if (rnd.NextDouble() < 0.38)
                                AddDrumLabel(racks, dpos, side, labelMats[rnd.Next(labelMats.Length)], rnd);
                        }
                    }
                }

                // solid volume for the whole run: hands stop at it, the walking body is blocked
                AddSolidBox(racks, "RackSolid", new Vector3(x, 2.0f, RackStartZ + runLen * 0.5f), new Vector3(0.9f, 4f, runLen));

                // Yellow end guards at the aisle end of each run.
                var yellow = Mat("GuardYellow", new Color(0.98f, 0.8f, 0.05f), 0.4f);
                Prim("Guard", PrimitiveType.Cube, racks, new Vector3(x, 0.3f, RackStartZ - 0.55f),
                    new Vector3(1.5f, 0.12f, 0.12f), yellow);
                foreach (var sx in new[] { -0.75f, 0.75f })
                    Prim("GuardPost", PrimitiveType.Cube, racks, new Vector3(x + sx, 0.3f, RackStartZ - 0.55f),
                        new Vector3(0.12f, 0.6f, 0.12f), yellow);

                // Floor pallets with drums beside the aisle.
                foreach (var z in new[] { -2.0f, -6.5f })
                {
                    var px = side * 2.95f;
                    Prim("FloorPallet", PrimitiveType.Cube, racks, new Vector3(px, 0.07f, z),
                        new Vector3(1.2f, 0.14f, 1.2f), wood);
                    for (var i = 0; i < 4; i++)
                    {
                        var fpos = new Vector3(px + (i % 2 - 0.5f) * 0.58f, 0.14f + 0.44f, z + (i / 2 - 0.5f) * 0.58f);
                        var fd = MeshObj("FloorDrum", racks, drum, fpos, new Vector3(0.56f, 0.88f, 0.56f), PickDrum(rnd));
                        fd.transform.localRotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f);
                        if (rnd.NextDouble() < 0.55)
                            AddDrumLabel(racks, fpos, side, labelMats[rnd.Next(labelMats.Length)], rnd);
                    }

                    AddSolidBox(racks, "PalletSolid", new Vector3(px, 0.5f, z), new Vector3(1.2f, 1.0f, 1.2f));
                }
            }

            // Safety boards on the near end of each run, like Background.png.
            BuildRackSign(racks, "SIGN_SafetyEquipment", new Vector3(-RackX - 0.4f, 2.55f, RackStartZ - 0.2f), new Vector2(0.72f, 0.98f));
            BuildRackSign(racks, "SIGN_SafetyFirst", new Vector3(-RackX + 0.42f, 2.55f, RackStartZ - 0.2f), new Vector2(0.72f, 0.98f));
            BuildRackSign(racks, "SIGN_WarningHazardous", new Vector3(-RackX - 0.4f, 1.2f, RackStartZ - 0.2f), new Vector2(0.78f, 0.34f));
            BuildRackSign(racks, "SIGN_CautionHazardous", new Vector3(-RackX + 0.42f, 1.2f, RackStartZ - 0.2f), new Vector2(0.78f, 0.34f));
            BuildRackSign(racks, "SIGN_DangerHazard", new Vector3(RackX, 2.55f, RackStartZ - 0.2f), new Vector2(0.8f, 1.1f));
            BuildRackSign(racks, "SIGN_SafetyStart", new Vector3(RackX, 1.2f, RackStartZ - 0.2f), new Vector2(0.98f, 0.42f));
            MarkStatic(racks);
        }

        private static Material LabelMat(string name, string file)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(DesignerDir + "/Drum label/" + file + ".png");
            return Mat(name, Color.white, 0.35f, 0f, tex, null, false, true);
        }

        // Small GHS sticker on the aisle-facing side of a rack drum.
        private static void AddDrumLabel(Transform parent, Vector3 drumCentre, float side, Material mat,
            System.Random rnd)
        {
            var pos = drumCentre + new Vector3(-side * 0.287f, (float)(rnd.NextDouble() - 0.5) * 0.12f,
                (float)(rnd.NextDouble() - 0.5) * 0.08f);
            QuadObj("Label", parent, pos, new Vector3(0f, 90f * side, (float)(rnd.NextDouble() - 0.5) * 8f),
                new Vector2(0.34f, 0.37f), mat);
        }

        private static void BuildRackSign(Transform parent, string tex, Vector3 pos, Vector2 size)
        {
            var mat = Mat(tex, Color.white, 0f, 0f, EnvTex(tex), null, true, true);
            QuadObj(tex, parent, pos, Vector3.zero, size, mat);
        }

        // Floor stains, hanging lamps, sky-light shafts, wall extinguishers.
        private static void BuildDressing(Transform env)
        {
            var dress = new GameObject("Dressing").transform;
            dress.SetParent(env, false);

            var stains = new[]
            {
                ("STAIN_Blood", new Vector3(2.7f, 0.016f, 1.0f), 1.3f, 20f),
                ("STAIN_Rust", new Vector3(-0.9f, 0.016f, 2.9f), 1.9f, 80f),
                ("STAIN_Oil", new Vector3(-2.6f, 0.016f, -5.4f), 1.5f, 140f),
                ("STAIN_Rust", new Vector3(1.4f, 0.016f, -8.2f), 1.2f, 30f)
            };
            var i = 0;
            foreach (var (tex, pos, size, yaw) in stains)
            {
                var m = MatAlpha("Stain_" + tex, EnvTex(tex), Color.white, false);
                QuadObj("Stain" + i++, dress, pos, new Vector3(90f, yaw, 0f), new Vector2(size, size), m);
            }

            // Hanging industrial lamps on the roof beams.
            var shade = Mat("LampShade", new Color(0.16f, 0.17f, 0.19f), 0.4f, 0.7f);
            var tube = Mat("LampTube", new Color(1f, 0.98f, 0.9f), 0f, 0f, null, new Color(2.6f, 2.5f, 2.3f), true);
            var cable = Mat("LampCable", new Color(0.1f, 0.1f, 0.1f), 0.2f);
            foreach (var z in new[] { -10f, -6f, -2f, 2f, 6f, 10f, 14f })
            {
                foreach (var x in new[] { -3.2f, 3.2f })
                {
                    Prim("LampCable", PrimitiveType.Cylinder, dress, new Vector3(x, 6.7f, z),
                        new Vector3(0.015f, 0.38f, 0.015f), cable);
                    Prim("LampShade", PrimitiveType.Cube, dress, new Vector3(x, 6.32f, z),
                        new Vector3(0.34f, 0.08f, 1.3f), shade);
                    Prim("LampTube", PrimitiveType.Cube, dress, new Vector3(x, 6.26f, z),
                        new Vector3(0.18f, 0.04f, 1.1f), tube);
                }
            }

            // Soft shafts of daylight under some sky-lights (two crossed quads each, additive).
            var shaftTex = EnvTex("FX_Shaft");
            var shaft = MatAlpha("Shaft", shaftTex, new Color(1f, 0.97f, 0.88f, 0.16f), true);
            foreach (var z in new[] { -4f, 4f, 12f })
            {
                foreach (var x in new[] { -3f, 3f })
                {
                    QuadObj("Shaft", dress, new Vector3(x, 3.9f, z), Vector3.zero, new Vector2(2.0f, 7.2f), shaft);
                    QuadObj("Shaft", dress, new Vector3(x, 3.9f, z), new Vector3(0f, 90f, 0f), new Vector2(2.4f, 7.2f), shaft);
                }
            }

            // Wall extinguishers (+ yellow pillars at the far wall).
            var pillar = Mat("PillarYellow", new Color(0.98f, 0.8f, 0.08f), 0.35f);
            foreach (var px in new[] { -2.4f, 2.4f })
                Box("Pillar", dress, new Vector3(px, 1.6f, 15.65f), new Vector3(0.45f, 3.2f, 0.45f), pillar);
            BuildExtinguisher(dress, new Vector3(-2.4f, 0f, 15.38f), 180f);
            BuildExtinguisher(dress, new Vector3(2.4f, 0f, 15.38f), 180f);
            BuildExtinguisher(dress, new Vector3(-6.97f, 0f, 0.4f), 90f);
            BuildExtinguisher(dress, new Vector3(6.97f, 0f, 0.4f), -90f);
            BuildExtinguisher(dress, new Vector3(-6.97f, 0f, 14.6f), 90f);
            BuildExtinguisher(dress, new Vector3(6.97f, 0f, 14.6f), -90f);
            BuildExtinguisher(dress, new Vector3(-6.97f, 0f, -7.0f), 90f);
            BuildExtinguisher(dress, new Vector3(6.97f, 0f, -7.0f), -90f);
            MarkStatic(dress);
        }

        // yaw = direction the extinguisher faces (0 = +z).
        private static void BuildExtinguisher(Transform parent, Vector3 pos, float yaw)
        {
            var red = Mat("ExtinguisherRed", new Color(0.8f, 0.07f, 0.05f), 0.6f);
            var black = Mat("ExtinguisherBlack", new Color(0.06f, 0.06f, 0.06f), 0.3f);
            var steel = Mat("TrolleySteel", new Color(0.6f, 0.62f, 0.65f), 0.5f, 0.8f);
            var white = Mat("SignWhite", Color.white, 0.2f);
            var holder = new GameObject("Extinguisher").transform;
            holder.SetParent(parent, false);
            holder.position = pos;
            holder.rotation = Quaternion.Euler(0f, yaw, 0f);

            Prim("Body", PrimitiveType.Cylinder, holder, new Vector3(0f, 1.1f, 0.12f), new Vector3(0.17f, 0.26f, 0.17f), red);
            Prim("Neck", PrimitiveType.Cylinder, holder, new Vector3(0f, 1.4f, 0.12f), new Vector3(0.07f, 0.05f, 0.07f), black);
            Prim("Handle", PrimitiveType.Cube, holder, new Vector3(0f, 1.47f, 0.12f), new Vector3(0.05f, 0.03f, 0.16f), black);
            Prim("Hose", PrimitiveType.Cube, holder, new Vector3(0.09f, 1.22f, 0.04f), new Vector3(0.025f, 0.28f, 0.025f), black);
            Prim("Strap", PrimitiveType.Cylinder, holder, new Vector3(0f, 1.2f, 0.12f), new Vector3(0.19f, 0.015f, 0.19f), steel);
            Prim("SignBack", PrimitiveType.Cube, holder, new Vector3(0f, 1.85f, 0.01f), new Vector3(0.34f, 0.34f, 0.015f), red);
            Prim("SignMark", PrimitiveType.Cube, holder, new Vector3(0f, 1.85f, 0.002f), new Vector3(0.09f, 0.22f, 0.015f), white);
        }

        private static DrumCallout[] BuildHeroRack(Transform env, PresentableArt art, out Transform focus,
            out PokeTarget[] pokes)
        {
            const float rackZ = 6.2f;
            var rack = PlaceModel("3D/Shelf", "HeroRack", env, new Vector3(0f, 0f, rackZ), 0f);
            var surface = FindBottomSurface(rack, rackZ);
            var rackBlue = Mat("RackUpright", new Color(0.08f, 0.26f, 0.7f), 0.4f, 0.4f);
            var rackOrange = Mat("RackBeam", new Color(0.95f, 0.4f, 0.05f), 0.4f, 0.3f);
            foreach (var r in rack.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.name.StartsWith("Shelves_Brushed metal_0.001"))
                    r.sharedMaterial = rackOrange;
                else if (r.name.StartsWith("Shelves_Brushed metal_0"))
                    r.sharedMaterial = rackBlue;
            }


            float palletH;
            if (Sc01UseReferenceHall)
            {
                // reference render: no shelf, the four drums stand in a row on two wooden pallets in front of a concrete wall
                foreach (var rr in rack.GetComponentsInChildren<Renderer>())
                    rr.enabled = false;
                surface = 0f;
                palletH = 0.14f;
                BuildHeroPallets(env, rackZ, palletH); // world coordinates: the rack root itself sits at z = rackZ
            }
            else
            {
                var pallet = Mat("PalletWood", new Color(0.62f, 0.45f, 0.26f), 0.15f);
                palletH = 0.12f;
                var heroPallet = Box("HeroPallet", rack.transform, new Vector3(0f, surface + palletH * 0.5f, rackZ),
                    new Vector3(2.75f, palletH, 0.7f), pallet);
                heroPallet.layer = SolidLayer;
                foreach (var ux in new[] { -1.43f, 1.43f })
                    AddSolidBox(rack.transform, "HeroUpright", new Vector3(ux, 1.97f, rackZ), new Vector3(0.1f, 3.95f, 0.78f));
            }

            var labelMesh = CurvedLabelMesh(0.3f, 0.36f);
            var labels = new[]
            {
                AssetDatabase.LoadAssetAtPath<Texture2D>(DesignerDir + "/Drum label/faded.png"),
                null,
                AssetDatabase.LoadAssetAtPath<Texture2D>(DesignerDir + "/Drum label/Methanol.png"),
                AssetDatabase.LoadAssetAtPath<Texture2D>(DesignerDir + "/Drum label/Isopropanol.png")
            };
            var captions = new[] { "Faded Label", "No Label", "Mismatched GHS vs SDS", "GHS vs SDS Matched" };

            var callouts = new DrumCallout[4];
            pokes = new PokeTarget[4];
            for (var i = 0; i < 4; i++)
            {
                var x = -1.02f + i * 0.68f + (Sc01UseReferenceHall ? Sc01HeroShift : 0f);
                var drum = PlaceModel("3D/Drum", "HeroDrum_" + (i + 1), rack.transform,
                    new Vector3(x, surface + palletH, rackZ), 180f + (i - 1.5f) * 6f, out var radius, out var height);

                if (labels[i] != null)
                {
                    var label = new GameObject("Label");
                    label.transform.SetParent(drum.transform, false);
                    label.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
                    label.transform.rotation = Quaternion.identity;
                    label.transform.localScale = Vector3.one * ((radius + 0.004f) / 0.3f);
                    label.AddComponent<MeshFilter>().sharedMesh = labelMesh;
                    label.AddComponent<MeshRenderer>().sharedMaterial =
                        Mat("Label_" + (i + 1), Color.white, 0.35f, 0f, labels[i], null, false, true);
                }

                // Trigger volume a little fatter than the drum so a gloved fingertip cannot slip past.
                var cap = drum.AddComponent<CapsuleCollider>();
                cap.isTrigger = true;
                cap.radius = radius + 0.05f;
                cap.height = height + 0.04f;
                cap.center = new Vector3(0f, height * 0.5f, 0f);
                pokes[i] = drum.AddComponent<PokeTarget>();

                // solid body so the glove (and the walking user) stops at the drum surface
                var solid = new GameObject("Solid");
                solid.transform.SetParent(drum.transform, false);
                solid.layer = SolidLayer;
                var sc = solid.AddComponent<CapsuleCollider>();
                sc.radius = radius * 0.98f;
                sc.height = height;
                sc.center = new Vector3(0f, height * 0.5f, 0f);

                var callout = drum.AddComponent<DrumCallout>();
                var so = new SerializedObject(callout);
                so.FindProperty("art").objectReferenceValue = art;
                so.FindProperty("number").intValue = i + 1;
                so.FindProperty("caption").stringValue = captions[i];
                so.FindProperty("bubbleHeight").floatValue = height + 0.1f;
                so.FindProperty("bubbleOffset").vector3Value = new Vector3(0f, 0f, -0.42f);
                so.FindProperty("numberColor").colorValue = Color.white;
                so.ApplyModifiedPropertiesWithoutUndo();
                callouts[i] = callout;
            }

            focus = Marker("RackFocus", rack.transform, new Vector3(0f, 1f, rackZ), 0f);
            return callouts;
        }

        private static Texture2D RoomTex(string n) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>(ArtRoot + "/2D/Env/" + n + ".png");

        private static Material TiledMat(string name, string tex, Vector2 tiling, float smooth, float metal, Color tint)
        {
            var m = Mat(name, tint, smooth, metal, RoomTex(tex));
            m.SetTextureScale("_BaseMap", tiling);
            return m;
        }

        // Chemical storage room modelled on Scene 02 BG.jpg (viewed from Spawn_SC02, facing -z: viewer-left is +x).
        // Left wall: entry door, vent, extinguisher, conduit. Right wall: fans, hand sign, eye-wash.
        // Back wall: glass cabinet and the compatibility chart. Sits 40 m to the side and is hidden until MCQ 1 ends.
        private static CompartmentDoor[] BuildSc02Room(Transform env, PresentableArt art, out ChartViewer chart,
            out ContainerInspect inspect, out ContainerPlacement placement)
        {
            inspect = null;
            placement = null;
            const float ox = 40f;
            const float xL = ox + 4f;   // inner face of the viewer-left wall
            const float xR = ox - 4f;   // inner face of the viewer-right wall
            const float zBack = -3.29f; // inner face of the back wall
            var room = new GameObject("Room").transform;
            room.SetParent(env, false);

            var floorMat = TiledMat("RoomFloor2", "SC02_Floor", new Vector2(4.1f, 3.4f), 0.4f, 0.05f, Color.white);
            var wallBack = TiledMat("RoomWallBack", "SC02_Wall", new Vector2(4.1f, 1.75f), 0.15f, 0f, Color.white);
            var wallSide = TiledMat("RoomWallSide", "SC02_Wall", new Vector2(3.4f, 1.75f), 0.15f, 0f, Color.white);
            var plinthMat = TiledMat("RoomPlinth", "SC02_Floor", new Vector2(4f, 0.6f), 0.3f, 0.05f,
                new Color(1.25f, 1.25f, 1.25f));
            var ceilMat = Mat("RoomCeiling", new Color(0.36f, 0.38f, 0.41f), 0.2f, 0.2f);
            var tube = Mat("RoomTube", Color.white, 0f, 0f, null, new Color(1.6f, 1.65f, 1.7f), true);
            var housing = Mat("RoomTubeHousing", new Color(0.55f, 0.57f, 0.6f), 0.4f, 0.6f);
            var frameMat = Mat("DoorFrame", new Color(0.55f, 0.58f, 0.62f), 0.45f, 0.8f);
            var conduit = Mat("RoomConduit", new Color(0.5f, 0.53f, 0.57f), 0.4f, 0.7f);
            var glass = Mat("CabinetGlass", new Color(0.72f, 0.88f, 1f, 0.28f), 0.92f, 0.04f);
            glass.SetFloat("_Surface", 1f);
            glass.SetOverrideTag("RenderType", "Transparent");
            glass.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            glass.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            glass.SetInt("_ZWrite", 0);
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.renderQueue = (int)RenderQueue.Transparent;
            var puffMat = MatAlpha("SmokePuff", null, new Color(0.82f, 0.84f, 0.86f, 0.4f), false);
            var solid = LayerMask.NameToLayer("SolidProps");

            void Shell(string name, Vector3 pos, Vector3 size, Material mat)
            {
                var go = Box(name, room, pos, size, mat);
                if (solid >= 0)
                    go.layer = solid;
            }

            var floor = Box("Floor", room, new Vector3(ox, -0.05f, 0f), new Vector3(8.2f, 0.1f, 6.8f), floorMat);
            floor.AddComponent<TeleportationArea>();
            Shell("Wall_Back", new Vector3(ox, 1.7f, -3.35f), new Vector3(8.2f, 3.5f, 0.12f), wallBack);
            Shell("Wall_Front", new Vector3(ox, 1.7f, 3.35f), new Vector3(8.2f, 3.5f, 0.12f), wallBack);
            Shell("Wall_Left", new Vector3(xL + 0.06f, 1.7f, 0f), new Vector3(0.12f, 3.5f, 6.8f), wallSide);
            Shell("Wall_Right", new Vector3(xR - 0.06f, 1.7f, 0f), new Vector3(0.12f, 3.5f, 6.8f), wallSide);
            Shell("Ceiling", new Vector3(ox, 3.46f, 0f), new Vector3(8.2f, 0.08f, 6.8f), ceilMat);
            Shell("Plinth", new Vector3(ox, 0.08f, -2.7f), new Vector3(8f, 0.16f, 1.1f), plinthMat);

            // two fluorescent fixtures across the back half, conduit run along the back wall
            for (var i = 0; i < 2; i++)
            {
                var tx = ox + (i == 0 ? 1.7f : -1.7f);
                Box("TubeHousing", room, new Vector3(tx, 3.4f, -0.6f), new Vector3(2.5f, 0.05f, 0.24f), housing, false);
                Box("Tube", room, new Vector3(tx, 3.37f, -0.6f), new Vector3(2.3f, 0.03f, 0.14f), tube, false);
            }

            var run = Prim("ConduitRun", PrimitiveType.Cylinder, room, new Vector3(ox, 3.12f, zBack + 0.05f),
                new Vector3(0.05f, 3.9f, 0.05f), conduit);
            run.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            var lamp = new GameObject("RoomLight");
            lamp.transform.SetParent(room, false);
            lamp.transform.position = new Vector3(ox, 3.0f, 0.2f);
            var point = lamp.AddComponent<Light>();
            point.type = LightType.Point;
            point.color = new Color(0.92f, 0.96f, 1f);
            point.intensity = 2.6f;
            point.range = 11f;
            point.shadows = LightShadows.None;

            BuildLeftWall(room, xL, conduit, frameMat);
            BuildRightWall(room, xR);

            GameObject containers = null;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ArtRoot + "/3D/Sc02Containers.glb") != null)
            {
                // long axis across the view like BG.jpg; labels (+x in the glb) turn to face the player (+z)
                containers = PlaceModel("3D/Sc02Containers", "Containers", room, new Vector3(ox + 0.2f, 0f, -0.77f), -90f);
                // a slightly smaller pallet keeps the outer containers within a lean of the Stand Here marker
                containers.transform.localScale = Vector3.one * 0.82f;
            }

            if (containers != null)
            {
                foreach (var r in containers.GetComponentsInChildren<Renderer>())
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
            }

            // cabinet contents are cloned from the pallet meshes, so build them before the pallet nodes are renamed
            var doors = BuildGlassCabinet(room, art, glass, frameMat, puffMat, new Vector3(ox + 0.6f, 0f, -1.55f),
                containers, out var slots, out var slotCompartments);
            inspect = BuildContainerInspect(room, art, containers);
            placement = BuildPlacement(room, art, inspect, doors, slots, slotCompartments);

            // wall chart right of the cabinet (BG.jpg). Unscaled holder so the large ChartViewer canvas is not distorted.
            var chartGo = new GameObject("WallChart");
            chartGo.transform.SetParent(room, false);
            chartGo.transform.position = new Vector3(ox - 2.5f, 1.8f, zBack + 0.03f);
            chartGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // local +z points at the wall
            // the chart picture keeps its own proportions (about 1.1 : 1)
            var chartAspect = art.chartSc02 != null ? art.chartSc02.rect.width / art.chartSc02.rect.height : 1.1f;
            var chartH = 1.2f;
            var chartW = chartH * chartAspect;
            var chartMat = MatAlpha("ChartWallA", art.chartSc02 != null ? art.chartSc02.texture : null, Color.white, false);
            QuadObj("ChartFace", chartGo.transform, Vector3.zero, Vector3.zero, new Vector2(chartW, chartH), chartMat);
            var chartCol = chartGo.AddComponent<BoxCollider>();
            chartCol.isTrigger = true;
            chartCol.size = new Vector3(chartW, chartH, 0.1f);
            chartGo.AddComponent<PokeTarget>();
            chart = chartGo.AddComponent<ChartViewer>();
            SetRef(chart, "art", art);
            SetRef(chart, "chart", art.chartSc02);
            if (inspect != null)
                SetRef(inspect, "chart", chart);
            return doors;
        }

        private static void BuildLeftWall(Transform room, float xL, Material conduit, Material frameMat)
        {
            var doorMat = Mat("EntryDoor2", new Color(0.2f, 0.23f, 0.26f), 0.4f, 0.55f);
            var doorFrame = Mat("EntryDoorFrame", new Color(0.3f, 0.33f, 0.37f), 0.4f, 0.6f);
            var kick = Mat("EntryDoorKick", new Color(0.14f, 0.16f, 0.18f), 0.5f, 0.6f);
            var steel = Mat("TrolleySteel", new Color(0.6f, 0.62f, 0.65f), 0.5f, 0.8f);
            const float dz = 0.7f;
            Box("EntryDoorFrame", room, new Vector3(xL - 0.04f, 1.1f, dz), new Vector3(0.08f, 2.26f, 1.3f), doorFrame, false);
            Box("EntryDoor", room, new Vector3(xL - 0.09f, 1.08f, dz), new Vector3(0.05f, 2.14f, 1.1f), doorMat, false);
            Box("EntryDoorHandle", room, new Vector3(xL - 0.15f, 1.05f, dz - 0.42f), new Vector3(0.05f, 0.04f, 0.16f), steel, false);
            Box("EntryDoorPlate", room, new Vector3(xL - 0.13f, 1.18f, dz - 0.42f), new Vector3(0.02f, 0.2f, 0.06f), steel, false);
            Box("EntryDoorKick", room, new Vector3(xL - 0.12f, 0.2f, dz), new Vector3(0.03f, 0.3f, 1.0f), kick, false);

            var vent = QuadObj("WallVent", room, new Vector3(xL - 0.02f, 0.62f, -2.0f), Vector3.zero,
                new Vector2(0.7f, 0.7f), Mat("RoomVent", Color.white, 0.3f, 0.3f, RoomTex("SC02_Louvre")));
            vent.transform.rotation = Quaternion.Euler(0f, 90f, 0f); // visible side faces -x

            BuildExtinguisher(room, new Vector3(xL - 0.03f, 0f, -1.0f), -90f);
            Box("JunctionBox", room, new Vector3(xL - 0.04f, 1.45f, -2.75f), new Vector3(0.08f, 0.2f, 0.16f), frameMat, false);
            Prim("ConduitDrop", PrimitiveType.Cylinder, room, new Vector3(xL - 0.05f, 1.75f, -2.75f),
                new Vector3(0.04f, 1.6f, 0.04f), conduit);
            var run = Prim("ConduitSide", PrimitiveType.Cylinder, room, new Vector3(xL - 0.05f, 3.12f, -0.2f),
                new Vector3(0.05f, 3.1f, 0.05f), conduit);
            run.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        private static void BuildRightWall(Transform room, float xR)
        {
            // (z, y, size, spinning fan?)
            var layout = new[]
            {
                new Vector4(-1.55f, 2.45f, 0.95f, 1f),
                new Vector4(-0.2f, 2.7f, 1.05f, 1f),
                new Vector4(0.35f, 1.15f, 0.95f, 0f),
            };
            foreach (var l in layout)
            {
                if (l.w > 0.5f)
                {
                    BuildWallFan(room, new Vector3(xR, l.y, l.x), l.z);
                    continue;
                }

                var vent = QuadObj("WallLouvre", room, new Vector3(xR + 0.02f, l.y, l.x), Vector3.zero,
                    new Vector2(l.z, l.z), Mat("RoomVent", Color.white, 0.3f, 0.3f, RoomTex("SC02_Louvre")));
                vent.transform.rotation = Quaternion.Euler(0f, -90f, 0f); // visible side faces +x
            }

            var sign = QuadObj("HandSign", room, new Vector3(xR + 0.02f, 1.95f, -2.7f), Vector3.zero,
                new Vector2(0.4f, 0.4f), Mat("HandSign", Color.white, 0.2f, 0f, RoomTex("SC02_HandSign"), null, false, true));
            sign.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            BuildEyeWash(room, new Vector3(xR, 0f, -2.05f));
        }

        // Square steel frame with a guard over a spinning rotor, mounted on the viewer-right wall (looks toward +x).
        private static void BuildWallFan(Transform room, Vector3 pos, float size)
        {
            var blade = Mat("WallFanBlade", new Color(0.3f, 0.33f, 0.37f), 0.3f, 0.7f);
            var hubMat = Mat("FanHub", new Color(0.16f, 0.17f, 0.19f), 0.4f, 0.8f);
            var grille = Mat("FanGrille", Color.white, 0.35f, 0.5f, RoomTex("SC02_FanGrille"), null, false, true);
            var back = Mat("FanBack", new Color(0.04f, 0.045f, 0.05f), 0.1f, 0f);

            var holder = new GameObject("WallFan").transform;
            holder.SetParent(room, false);
            holder.position = pos;
            holder.rotation = Quaternion.Euler(0f, 90f, 0f); // local +z points into the room (+x)

            Prim("Backing", PrimitiveType.Cube, holder, new Vector3(0f, 0f, 0.004f),
                new Vector3(size * 0.96f, size * 0.96f, 0.01f), back);
            var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
            face.name = "Grille";
            face.transform.SetParent(holder, false);
            face.transform.localPosition = new Vector3(0f, 0f, 0.03f);
            face.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            face.transform.localScale = new Vector3(size, size, 1f);
            Object.DestroyImmediate(face.GetComponent<Collider>());
            var fr = face.GetComponent<MeshRenderer>();
            fr.sharedMaterial = grille;
            fr.shadowCastingMode = ShadowCastingMode.Off;
            fr.receiveShadows = false;

            var rotorBase = new GameObject("RotorBase").transform;
            rotorBase.SetParent(holder, false);
            rotorBase.localPosition = new Vector3(0f, 0f, 0.016f);
            rotorBase.localRotation = Quaternion.Euler(90f, 0f, 0f); // rotor plane = wall plane
            var rotor = new GameObject("Rotor").transform;
            rotor.SetParent(rotorBase, false);
            Prim("Hub", PrimitiveType.Cylinder, rotor, Vector3.zero, new Vector3(0.11f * size, 0.02f, 0.11f * size), hubMat);
            for (var k = 0; k < 5; k++)
            {
                var pivot = new GameObject("Blade").transform;
                pivot.SetParent(rotor, false);
                pivot.localRotation = Quaternion.Euler(0f, k * 72f, 0f);
                var p = Prim("Paddle", PrimitiveType.Cube, pivot, new Vector3(0.19f * size, 0f, 0f),
                    new Vector3(0.27f * size, 0.006f, 0.12f * size), blade);
                p.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            }

            var spin = rotor.gameObject.AddComponent<CeilingFanSpin>();
            var so = new SerializedObject(spin);
            so.FindProperty("degreesPerSecond").floatValue = 300f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Wall-hung eye-wash (BG.jpg): round bowl on a pipe stub, two yellow nozzle caps, green push plate and sign.
        private static void BuildEyeWash(Transform room, Vector3 pos)
        {
            var steel = Mat("EyeSteel", new Color(0.75f, 0.78f, 0.8f), 0.6f, 0.85f);
            var bowl = Mat("EyeBowl", new Color(0.82f, 0.85f, 0.88f), 0.55f, 0.6f);
            var inner = Mat("EyeBowlInner", new Color(0.35f, 0.38f, 0.42f), 0.4f, 0.4f);
            var yellow = Mat("EyeYellow", new Color(0.98f, 0.82f, 0.1f), 0.5f, 0f);
            var green = Mat("EyeGreen", new Color(0.1f, 0.62f, 0.3f), 0.5f, 0f);

            var holder = new GameObject("EyeWash").transform;
            holder.SetParent(room, false);
            holder.position = pos;
            holder.rotation = Quaternion.Euler(0f, 90f, 0f); // local +z points into the room
            Prim("Stub", PrimitiveType.Cylinder, holder, new Vector3(0f, 0.92f, 0.16f), new Vector3(0.05f, 0.16f, 0.05f), steel)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Prim("Plate", PrimitiveType.Cylinder, holder, new Vector3(0f, 0.92f, 0.01f), new Vector3(0.14f, 0.01f, 0.14f), steel)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Prim("BowlBody", PrimitiveType.Cylinder, holder, new Vector3(0f, 0.97f, 0.34f), new Vector3(0.42f, 0.06f, 0.42f), bowl);
            Prim("BowlBase", PrimitiveType.Cylinder, holder, new Vector3(0f, 0.88f, 0.34f), new Vector3(0.2f, 0.03f, 0.2f), bowl);
            Prim("BowlInner", PrimitiveType.Cylinder, holder, new Vector3(0f, 1.032f, 0.34f), new Vector3(0.36f, 0.004f, 0.36f), inner);
            Prim("BowlRim", PrimitiveType.Cylinder, holder, new Vector3(0f, 1.035f, 0.34f), new Vector3(0.44f, 0.006f, 0.44f), steel);
            Prim("Riser", PrimitiveType.Cylinder, holder, new Vector3(0f, 1.08f, 0.34f), new Vector3(0.03f, 0.05f, 0.03f), steel);
            for (var s = -1; s <= 1; s += 2)
            {
                Prim("Nozzle", PrimitiveType.Cylinder, holder, new Vector3(s * 0.09f, 1.14f, 0.34f), new Vector3(0.05f, 0.035f, 0.05f), yellow);
                Prim("NozzleArm", PrimitiveType.Cylinder, holder, new Vector3(s * 0.045f, 1.1f, 0.34f), new Vector3(0.02f, 0.05f, 0.02f), steel)
                    .transform.localRotation = Quaternion.Euler(0f, 0f, s * -60f);
            }

            Prim("PushPlate", PrimitiveType.Cube, holder, new Vector3(0.2f, 0.9f, 0.5f), new Vector3(0.02f, 0.02f, 0.2f), green);
            Prim("PushArm", PrimitiveType.Cylinder, holder, new Vector3(0.1f, 0.9f, 0.42f), new Vector3(0.012f, 0.1f, 0.012f), steel)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            var sign = PresentableUi.WorldCanvas("EyeSign", room, new Vector2(320f, 240f), 0.0011f, false, 4);
            sign.transform.position = pos + new Vector3(0.03f, 1.5f, 0f);
            sign.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            PresentableUi.Img(PresentableUi.Rect("Bg", sign.transform, Vector2.zero, Vector2.one), null, new Color(0.08f, 0.55f, 0.3f));
            PresentableUi.Text("Label", sign.transform, new Vector2(0.06f, 0.1f), new Vector2(0.94f, 0.9f), "EYE\nWASH",
                70f, Color.white, bold: true, font: TMP_Settings.defaultFontAsset);
        }

        private struct ContainerSpec
        {
            public string Node;
            public string Name;
            public string Title;
            public string Hazard;
            public string Storage;
        }

        // Pallet products -> mesh node in Sc02Containers.glb (nodes are unnamed; mapped by the label on each mesh):
        // Object_2 drum, Tank.001 white oxidizer can, Tank.002 black acid bottle, Tank.003 green cleaner canister,
        // Tank.004 red reactive jar, Retopo_Cube.006 spray bottle.
        private static readonly ContainerSpec[] ContainerSpecs =
        {
            new ContainerSpec { Node = "Object_2", Name = "Flammable", Title = "FLAMMABLE DRUM",
                Hazard = "Flammable liquid (isopropanol). Ignites easily; keep from heat and sparks.",
                Storage = "Flammables compartment" },
            new ContainerSpec { Node = "SM_WaterTank_M_Tank_0.001", Name = "Oxidizer", Title = "OXIDIZER PROPERTIES",
                Hazard = "Oxidizer (hydrogen peroxide). Feeds fires and reacts with fuels.",
                Storage = "Oxidizers compartment, away from flammables" },
            new ContainerSpec { Node = "SM_WaterTank_M_Tank_0.002", Name = "Acid", Title = "ACID BOTTLE",
                Hazard = "Corrosive acid (sulfuric). Burns skin, eyes and metal.", Storage = "Acids compartment" },
            new ContainerSpec { Node = "SM_WaterTank_M_Tank_0.003", Name = "Canister", Title = "CLEANER CANISTER",
                Hazard = "General cleaner (surface sanitizer). Causes serious eye irritation.",
                Storage = "General storage" },
            new ContainerSpec { Node = "SM_WaterTank_M_Tank_0.004", Name = "Reactive", Title = "REACTIVE JAR",
                Hazard = "Reactive metal (magnesium powder). Keep dry and away from water and acids.",
                Storage = "General storage, dry shelf" },
            new ContainerSpec { Node = "Retopo_Cube.006_Material.001_0", Name = "Spray", Title = "GENERAL CLEANER SPRAY",
                Hazard = "Surface sanitizer. Irritant; avoid eyes and do not mix with other cleaners.",
                Storage = "General storage" },
        };

        private static ContainerInspect BuildContainerInspect(Transform room, PresentableArt art, GameObject containers)
        {
            if (containers == null)
                return null;

            // a second, stray copy of the spray bottle hangs off the pallet edge
            var stray = FindDeep(containers.transform, "Cube.006_Material.001_0");
            if (stray != null)
                stray.gameObject.SetActive(false);

            var go = Child("ContainerInspect", room);
            var inspect = go.AddComponent<ContainerInspect>();
            SetRef(inspect, "art", art);
            SetRef(inspect, "scanMaterial", MatAlpha("ScanBeam", RoomTex("FX_ScanBeam"), Color.white, true));
            var so = new SerializedObject(inspect);
            var arr = so.FindProperty("entries");
            arr.arraySize = ContainerSpecs.Length;
            for (var i = 0; i < ContainerSpecs.Length; i++)
            {
                var spec = ContainerSpecs[i];
                var node = FindDeep(containers.transform, spec.Node);
                if (node == null)
                {
                    Debug.LogWarning("[Presentable] Container node missing: " + spec.Node);
                    continue;
                }

                node.name = "Container_" + spec.Name;
                if (spec.Name == "Flammable")
                {
                    // a smaller drum looks like something you can lift into the cabinet; keep it standing on the pallet
                    var dr = node.GetComponent<Renderer>();
                    var before = dr.bounds;
                    node.localScale *= 0.78f;
                    var after = dr.bounds;
                    node.position += new Vector3(before.center.x - after.center.x, before.min.y - after.min.y,
                        before.center.z - after.center.z);
                }

                var mf = node.GetComponent<MeshFilter>();
                var col = node.gameObject.AddComponent<BoxCollider>();
                col.isTrigger = true;
                if (mf != null && mf.sharedMesh != null)
                {
                    col.center = mf.sharedMesh.bounds.center;
                    col.size = mf.sharedMesh.bounds.size;
                }

                var poke = node.gameObject.AddComponent<PokeTarget>();
                var pso = new SerializedObject(poke);
                pso.FindProperty("reach").floatValue = 0.08f; // generous: a fingertip near the container is enough
                pso.ApplyModifiedPropertiesWithoutUndo();
                var e = arr.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("model").objectReferenceValue = node;
                e.FindPropertyRelative("title").stringValue = spec.Title;
                e.FindPropertyRelative("hazard").stringValue = spec.Hazard;
                e.FindPropertyRelative("storage").stringValue = spec.Storage;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return inspect;
        }

        private const float ShelfEyeY = 1.3f;     // eye-level board as built; CabinetRows lowers it for a seated user
        private const float ShelfTopOffset = 0.55f; // small top row above the eye-level board

        private static readonly string[] CompartmentTitles = { "Flammables", "Oxidizers", "Acids", "General Storage" };

        private static CompartmentDoor[] BuildGlassCabinet(Transform room, PresentableArt art, Material glass,
            Material frameMat, Material puffMat, Vector3 frontTarget, GameObject containers,
            out List<Transform> slots, out List<int> slotCompartments)
        {
            slots = new List<Transform>();
            slotCompartments = new List<int>();
            Transform rowsRoot = null;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ArtRoot + "/3D/Sc02Compartment.glb");
            if (asset == null)
            {
                Debug.LogWarning("[Presentable] Sc02Compartment.glb missing");
                return new CompartmentDoor[0];
            }

            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            model.name = "Compartment";
            model.transform.SetParent(room, false);
            model.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            model.transform.localScale = Vector3.one * 0.48f;
            var b = WorldBounds(model);
            model.transform.position += new Vector3(frontTarget.x, 0f, frontTarget.z) - new Vector3(b.center.x, b.min.y, b.max.z);

            var renderers = model.GetComponentsInChildren<Renderer>();
            Renderer body = null;
            var best = 0f;
            foreach (var r in renderers)
            {
                var v = r.bounds.size.x * r.bounds.size.y * r.bounds.size.z;
                if (v > best)
                {
                    best = v;
                    body = r;
                }
            }

            var doorMeshes = new List<Renderer>();
            var icons = new List<Renderer>();
            foreach (var r in renderers)
            {
                if (r == body)
                    continue;
                r.shadowCastingMode = ShadowCastingMode.Off;
                var s = r.bounds.size;
                var tall = s.y > 1.1f && Mathf.Min(s.x, s.z) < 0.35f;
                if (tall)
                    doorMeshes.Add(r);
                else
                    icons.Add(r);
            }

            var spreadX = Spread(doorMeshes, true);
            var byX = spreadX >= Spread(doorMeshes, false);
            doorMeshes.Sort((a, c) => (byX ? c.bounds.center.x : c.bounds.center.z)
                .CompareTo(byX ? a.bounds.center.x : a.bounds.center.z));

            var decalNames = new[] { "Flammables", "Oxidizers", "Acids", "General" };
            var doors = new List<CompartmentDoor>();
            for (var i = 0; i < doorMeshes.Count && i < 4; i++)
            {
                var mesh = doorMeshes[i];
                var db = mesh.bounds;
                var wideOnX = db.size.x >= db.size.z;
                var hingePos = wideOnX
                    ? new Vector3(db.min.x, db.center.y, db.center.z)
                    : new Vector3(db.center.x, db.center.y, db.min.z);
                var free = wideOnX
                    ? new Vector3(db.max.x, db.center.y, db.center.z)
                    : new Vector3(db.center.x, db.center.y, db.max.z);
                var rel = free - hingePos;
                var angle = (Quaternion.Euler(0f, 105f, 0f) * rel).z >= (Quaternion.Euler(0f, -105f, 0f) * rel).z
                    ? 105f : -105f;

                var hinge = new GameObject("Door_" + (i + 1)).transform;
                hinge.SetParent(model.transform, true);
                hinge.position = hingePos;
                mesh.transform.SetParent(hinge, true);
                mesh.enabled = false;

                var pane = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pane.name = "Glass";
                pane.transform.SetParent(hinge, true);
                pane.transform.position = db.center;
                pane.transform.rotation = Quaternion.identity;
                pane.transform.localScale = wideOnX
                    ? new Vector3(db.size.x * 0.78f, db.size.y * 0.9f, 0.02f)
                    : new Vector3(0.02f, db.size.y * 0.9f, db.size.z * 0.78f);
                Object.DestroyImmediate(pane.GetComponent<Collider>());
                var pr = pane.GetComponent<MeshRenderer>();
                pr.sharedMaterial = glass;
                pr.shadowCastingMode = ShadowCastingMode.Off;

                AddDoorFrame(hinge, db, frameMat);
                for (var p = 0; p < 3; p++)
                {
                    var puff = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    puff.name = "Puff" + p;
                    puff.transform.SetParent(hinge, false);
                    puff.transform.localPosition = hinge.InverseTransformPoint(db.center) + new Vector3(0f, 0.15f * p, 0.08f);
                    puff.transform.localScale = Vector3.one * 0.2f;
                    Object.DestroyImmediate(puff.GetComponent<Collider>());
                    puff.GetComponent<MeshRenderer>().sharedMaterial = puffMat;
                    puff.SetActive(false);
                }

                Renderer icon = null;
                var nearest = 999f;
                foreach (var candidate in icons)
                {
                    var d = (candidate.bounds.center - db.center).sqrMagnitude;
                    if (d < nearest)
                    {
                        nearest = d;
                        icon = candidate;
                    }
                }

                if (icon != null)
                {
                    icons.Remove(icon);
                    icon.enabled = false;
                }

                // big hazard icon + label printed on the glass (BG.jpg), rides along with the door
                var decal = GameObject.CreatePrimitive(PrimitiveType.Quad);
                decal.name = "Decal";
                decal.transform.SetParent(hinge, true);
                decal.transform.position = new Vector3(db.center.x, db.center.y + db.size.y * 0.03f, db.center.z + 0.03f);
                decal.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // visible from +z
                decal.transform.localScale = new Vector3(db.size.x * 0.72f, db.size.x * 0.72f * 2f, 1f);
                Object.DestroyImmediate(decal.GetComponent<Collider>());
                var dr = decal.GetComponent<MeshRenderer>();
                dr.sharedMaterial = MatAlpha("Decal_" + decalNames[i], RoomTex("SC02_Decal_" + decalNames[i]), Color.white, false);
                dr.shadowCastingMode = ShadowCastingMode.Off;
                dr.receiveShadows = false;

                var hit = new GameObject("Hit").transform;
                hit.SetParent(hinge, true);
                hit.SetPositionAndRotation(db.center, Quaternion.identity);
                var col = hit.gameObject.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = db.size + new Vector3(0.08f, 0.05f, 0.08f);
                hinge.gameObject.AddComponent<PokeTarget>();
                var door = hinge.gameObject.AddComponent<CompartmentDoor>();
                var so = new SerializedObject(door);
                so.FindProperty("openAngle").floatValue = angle;
                so.FindProperty("compartmentName").stringValue = i < CompartmentTitles.Length ? CompartmentTitles[i] : "";
                so.ApplyModifiedPropertiesWithoutUndo();
                // red / green glow of the door (off until the door gets a placement state)
                var glow = new GameObject("StateLight");
                glow.transform.SetParent(hinge, true);
                glow.transform.position = db.center + new Vector3(0f, 0f, 0.35f);
                var gl = glow.AddComponent<Light>();
                gl.type = LightType.Point;
                gl.range = 2.4f;
                gl.intensity = 2.2f;
                gl.shadows = LightShadows.None;
                gl.enabled = false;
                doors.Add(door);
            }

            if (body != null)
                body.enabled = false; // closed metal box; the glass doors show the compartments instead

            if (doorMeshes.Count > 0)
            {
                var shell = doorMeshes[0].bounds;
                for (var i = 1; i < doorMeshes.Count; i++)
                    shell.Encapsulate(doorMeshes[i].bounds);
                var cavity = Mat("CabinetCavity", new Color(0.16f, 0.18f, 0.2f), 0.2f, 0.3f);
                var backZ = shell.min.z - 0.55f;
                // solid cabinet: a thin wall at the glass plane (the glove stops at it like at a drum, the view fades
                // if the head goes in) and the two sides, so nothing can reach or walk into a compartment
                AddSolidBox(room, "CabinetFrontSolid", new Vector3(shell.center.x, shell.center.y, shell.max.z - 0.05f),
                    new Vector3(shell.size.x + 0.2f, shell.size.y + 0.14f, 0.08f));
                foreach (var sideX in new[] { shell.min.x - 0.1f, shell.max.x + 0.1f })
                    AddSolidBox(room, "CabinetSideSolid", new Vector3(sideX, shell.center.y, (shell.max.z + backZ) * 0.5f),
                        new Vector3(0.08f, shell.size.y + 0.14f, shell.max.z - backZ));
                var midZ = (shell.min.z + backZ) * 0.5f;
                Box("CabinetBack", room, new Vector3(shell.center.x, shell.center.y, backZ),
                    new Vector3(shell.size.x + 0.16f, shell.size.y + 0.12f, 0.05f), cavity, false);
                Box("CabinetTop", room, new Vector3(shell.center.x, shell.max.y + 0.03f, (shell.center.z + backZ) * 0.5f),
                    new Vector3(shell.size.x + 0.16f, 0.05f, shell.center.z - backZ), frameMat, false);
                // three rows per compartment: the floor, a middle board and an eye-level board (kept free for placing)
                // the eye-level board and the small top row live in one group that follows the user's eye height
                rowsRoot = new GameObject("AdjustableRows").transform;
                rowsRoot.SetParent(room, false);
                rowsRoot.gameObject.AddComponent<CabinetRows>();
                Box("Shelf_Eye", rowsRoot, new Vector3(shell.center.x, ShelfEyeY, midZ),
                    new Vector3(shell.size.x, 0.03f, 0.5f), frameMat, false);
                Box("Shelf_Top", rowsRoot, new Vector3(shell.center.x, ShelfEyeY + ShelfTopOffset, midZ),
                    new Vector3(shell.size.x, 0.03f, 0.5f), frameMat, false);

                // partitions so each door has its own compartment
                var edges = new List<float> { shell.max.x + 0.03f, shell.min.x - 0.03f };
                for (var i = 0; i + 1 < doorMeshes.Count; i++)
                    edges.Add((doorMeshes[i].bounds.center.x + doorMeshes[i + 1].bounds.center.x) * 0.5f);
                foreach (var ex in edges)
                    Box("Partition", room, new Vector3(ex, shell.center.y, midZ),
                        new Vector3(0.03f, shell.size.y, shell.min.z - backZ), frameMat, false);

                if (containers != null)
                {
                    var stockZ = backZ + 0.3f;
                    var floorY = 0.16f;
                    var shelfY = ShelfEyeY + ShelfTopOffset + 0.015f;
                    for (var i = 0; i < doorMeshes.Count && i < 4; i++)
                        StockCompartment(room, rowsRoot, containers.transform, i, doorMeshes[i].bounds.center.x, stockZ, floorY, shelfY);
                }

                // empty places the containers go into: one per container, three in General Storage
                var slotZ = backZ + 0.3f;
                var slotEye = ShelfEyeY + 0.015f; // the empty places are always on the eye-level row
                var slotRoot = new GameObject("Slots").transform;
                slotRoot.SetParent(rowsRoot, false);
                var slotList = slots;
                var compartmentList = slotCompartments;
                void AddSlot(int compartment, string label, float x, float y)
                {
                    var t = new GameObject("Slot_" + label).transform;
                    t.SetParent(slotRoot, false);
                    t.position = new Vector3(x, y, slotZ);
                    slotList.Add(t);
                    compartmentList.Add(compartment);
                }

                for (var i = 0; i < doorMeshes.Count && i < 4; i++)
                {
                    var cx = doorMeshes[i].bounds.center.x;
                    if (i < 3)
                    {
                        AddSlot(i, CompartmentTitles[i] + "_1", cx, slotEye);
                    }
                    else
                    {
                        AddSlot(i, "General_1", cx - 0.27f, slotEye);
                        AddSlot(i, "General_2", cx, slotEye);
                        AddSlot(i, "General_3", cx + 0.27f, slotEye);
                    }
                }
            }

            return doors.ToArray();
        }

        private static Transform FindNode(Transform root, string name) => FindDeep(root, name);

        // Clones a pallet product (mesh + materials) into a compartment, bottom-centre at target.
        private static void StockItem(Transform room, Transform src, Vector3 target, float yaw, float mul)
        {
            if (src == null)
                return;
            var mf = src.GetComponent<MeshFilter>();
            var mr = src.GetComponent<MeshRenderer>();
            if (mf == null || mr == null)
                return;
            var b = mr.bounds;
            var off = new Vector3(b.center.x, b.min.y, b.center.z) - src.position;
            var q = Quaternion.Euler(0f, yaw, 0f);
            var go = MeshObj("Stock_" + src.name, room, mf.sharedMesh, target - q * off * mul, src.lossyScale * mul, null);
            go.transform.rotation = q * src.rotation;
            go.GetComponent<MeshRenderer>().sharedMaterials = mr.sharedMaterials;
        }

        // 0 Flammables: drums. 1 Oxidizers: white cans. 2 Acids: black bottles. 3 General: cleaners and jars.
        private static void StockCompartment(Transform room, Transform rows, Transform pallet, int index, float cx, float z, float floorY,
            float shelfY)
        {
            var drum = FindNode(pallet, "Object_2");
            var oxidizer = FindNode(pallet, "SM_WaterTank_M_Tank_0.001");
            var acid = FindNode(pallet, "SM_WaterTank_M_Tank_0.002");
            var cleaner = FindNode(pallet, "SM_WaterTank_M_Tank_0.003");
            var jar = FindNode(pallet, "SM_WaterTank_M_Tank_0.004");
            var spray = FindNode(pallet, "Retopo_Cube.006_Material.001_0");
            Vector3 P(float dx, float y) => new Vector3(cx + dx, y, z);
            // three rows: the floor holds the big stock, the eye-level board stays empty for the containers,
            // the small top row (moves with the eye-level board) holds small stock
            switch (index)
            {
                case 0:
                    StockItem(room, drum, P(-0.2f, floorY), 0f, 0.62f);
                    StockItem(room, drum, P(0.2f, floorY), 25f, 0.62f);
                    StockItem(rows, drum, P(0f, shelfY), 10f, 0.32f);
                    break;
                case 1:
                    StockItem(room, oxidizer, P(-0.2f, floorY), 0f, 0.8f);
                    StockItem(room, oxidizer, P(0.2f, floorY), -8f, 0.8f);
                    StockItem(rows, oxidizer, P(-0.19f, shelfY), 6f, 0.5f);
                    StockItem(rows, oxidizer, P(0.19f, shelfY), -4f, 0.5f);
                    break;
                case 2:
                    StockItem(room, acid, P(-0.2f, floorY), 0f, 1f);
                    StockItem(room, acid, P(0.2f, floorY), 12f, 1f);
                    StockItem(rows, acid, P(-0.18f, shelfY), -6f, 0.6f);
                    StockItem(rows, acid, P(0.18f, shelfY), 10f, 0.6f);
                    break;
                default:
                    StockItem(room, cleaner, P(-0.2f, floorY), 0f, 0.85f);
                    StockItem(room, cleaner, P(0.2f, floorY), 8f, 0.85f);
                    StockItem(rows, jar, P(-0.3f, shelfY), 0f, 1f);
                    StockItem(rows, spray, P(0f, shelfY), 10f, 0.85f);
                    StockItem(rows, spray, P(0.3f, shelfY), -10f, 0.85f);
                    break;
            }
        }

        private static ContainerPlacement BuildPlacement(Transform room, PresentableArt art, ContainerInspect inspect,
            CompartmentDoor[] doors, List<Transform> slots, List<int> slotCompartments)
        {
            if (inspect == null || doors == null || doors.Length < 4)
                return null;
            var go = Child("ContainerPlacement", room);
            var placement = go.AddComponent<ContainerPlacement>();
            SetRef(placement, "art", art);
            SetRef(placement, "inspect", inspect);
            SetRef(placement, "ghostMaterial", MatAlpha("SlotGhost", null, new Color(0.3f, 1f, 0.5f, 0.5f), false));
            SetRef(placement, "rows", room.GetComponentInChildren<CabinetRows>(true));
            SetRef(placement, "tapMarkMaterial", MatAlpha("SlotTapMark", art.ringDashed != null ? art.ringDashed.texture : null,
                new Color(0.35f, 1f, 0.55f, 0.9f), true));
            var so = new SerializedObject(placement);
            var d = so.FindProperty("doors");
            d.arraySize = doors.Length;
            for (var i = 0; i < doors.Length; i++)
                d.GetArrayElementAtIndex(i).objectReferenceValue = doors[i];
            // container order = ContainerSpecs: flammable drum, oxidizer, acid, cleaner canister, reactive jar, spray
            var compartments = new[] { 0, 1, 2, 3, 3, 3 };
            var scales = new[] { 0.85f, 0.8f, 0.9f, 0.7f, 1f, 1f };
            var cc = so.FindProperty("containerCompartment");
            cc.arraySize = compartments.Length;
            var ps = so.FindProperty("placedScale");
            ps.arraySize = scales.Length;
            for (var i = 0; i < compartments.Length; i++)
            {
                cc.GetArrayElementAtIndex(i).intValue = compartments[i];
                ps.GetArrayElementAtIndex(i).floatValue = scales[i];
            }

            var sa = so.FindProperty("slotAnchors");
            sa.arraySize = slots.Count;
            var sc = so.FindProperty("slotCompartment");
            sc.arraySize = slots.Count;
            for (var i = 0; i < slots.Count; i++)
            {
                sa.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
                sc.GetArrayElementAtIndex(i).intValue = slotCompartments[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return placement;
        }

        private static float Spread(List<Renderer> list, bool axisX)
        {
            if (list.Count == 0)
                return 0f;
            var min = 999f;
            var max = -999f;
            foreach (var r in list)
            {
                var v = axisX ? r.bounds.center.x : r.bounds.center.z;
                min = Mathf.Min(min, v);
                max = Mathf.Max(max, v);
            }

            return max - min;
        }

        private static void AddDoorFrame(Transform hinge, Bounds db, Material mat)
        {
            void Bar(string name, Vector3 pos, Vector3 size)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(hinge, true);
                go.transform.position = pos;
                go.transform.localScale = size;
                Object.DestroyImmediate(go.GetComponent<Collider>());
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }

            var y = db.size.y;
            var x = Mathf.Max(db.size.x, 0.04f);
            var z = Mathf.Max(db.size.z, 0.04f);
            var wideOnX = db.size.x >= db.size.z;
            var t = 0.035f;
            if (wideOnX)
            {
                Bar("Frame", db.center + Vector3.up * (y * 0.5f), new Vector3(x, t, t));
                Bar("Frame", db.center - Vector3.up * (y * 0.5f), new Vector3(x, t, t));
                Bar("Frame", db.center + Vector3.right * (x * 0.5f), new Vector3(t, y, t));
                Bar("Frame", db.center - Vector3.right * (x * 0.5f), new Vector3(t, y, t));
            }
            else
            {
                Bar("Frame", db.center + Vector3.up * (y * 0.5f), new Vector3(t, t, z));
                Bar("Frame", db.center - Vector3.up * (y * 0.5f), new Vector3(t, t, z));
                Bar("Frame", db.center + Vector3.forward * (z * 0.5f), new Vector3(t, y, t));
                Bar("Frame", db.center - Vector3.forward * (z * 0.5f), new Vector3(t, y, t));
            }
        }

        private static void BuildSigns(Transform env, PresentableArt art)
        {
            var exit = PresentableUi.WorldCanvas("Sign_ProductionFloor", env, new Vector2(900f, 220f), 0.0022f, false, 2);
            exit.transform.position = new Vector3(4.4f, 3.5f, 15.9f);
            var bgRt = PresentableUi.Rect("Bg", exit.transform, Vector2.zero, Vector2.one);
            PresentableUi.Img(bgRt, art.roundedPanel, new Color(0.98f, 0.8f, 0.1f));
            PresentableUi.Text("Text", exit.transform, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f),
                "Production Floor A1  \u2192", 96f, new Color(0.08f, 0.08f, 0.08f), bold: true,
                font: art.englishFont);
        }

        // ---------------------------------------------------------------- fans / trolley

        // Large 3-blade industrial fans hung from the roof beams. Big, low enough to be seen from the
        // aisle, with one painted blade tip so the spin reads at a glance.
        private static void BuildCeilingFans(Transform env, Vector3[] spots = null, float mountY = 7.075f, float hubHeight = 5.4f, float planScale = 1f)
        {
            var hubMat = Mat("FanHub", new Color(0.16f, 0.17f, 0.19f), 0.4f, 0.8f);
            var rodMat = Mat("FanRod", new Color(0.22f, 0.23f, 0.25f), 0.35f, 0.8f);
            var tipMat = Mat("FanTip", new Color(0.9f, 0.35f, 0.05f), 0.3f, 0.3f);
            var blades = new[]
            {
                Mat("FanBlade_A", new Color(0.55f, 0.57f, 0.6f), 0.32f, 0.85f),
                Mat("FanBlade_B", new Color(0.46f, 0.48f, 0.5f), 0.28f, 0.85f),
                Mat("FanBlade_C", new Color(0.6f, 0.58f, 0.55f), 0.36f, 0.8f)
            };

            var beamBottom = mountY;
            var hubY = hubHeight;
            var rodLength = beamBottom - hubY - 0.22f;
            foreach (var spot in spots ?? new[] { new Vector3(0f, mountY, -10f), new Vector3(0f, mountY, -2f), new Vector3(0f, mountY, 6f), new Vector3(0f, mountY, 14f) })
            {
                var fan = new GameObject("CeilingFan").transform;
                fan.SetParent(env, false);
                fan.position = spot;
                fan.localScale = new Vector3(planScale, 1f, planScale); // smaller blades where the trusses are close

                Prim("MountPlate", PrimitiveType.Cylinder, fan, new Vector3(0f, -0.02f, 0f),
                    new Vector3(0.3f, 0.02f, 0.3f), hubMat);
                Prim("DownRod", PrimitiveType.Cylinder, fan, new Vector3(0f, -rodLength * 0.5f, 0f),
                    new Vector3(0.07f, rodLength * 0.5f, 0.07f), rodMat);
                Prim("Canopy", PrimitiveType.Cylinder, fan, new Vector3(0f, -rodLength - 0.05f, 0f),
                    new Vector3(0.36f, 0.07f, 0.36f), hubMat);

                var rotor = new GameObject("Rotor").transform;
                rotor.SetParent(fan, false);
                rotor.localPosition = new Vector3(0f, -rodLength - 0.22f, 0f);
                Prim("Motor", PrimitiveType.Cylinder, rotor, Vector3.zero, new Vector3(0.44f, 0.12f, 0.44f), hubMat);
                for (var k = 0; k < 3; k++)
                {
                    var pivot = new GameObject("Blade" + k).transform;
                    pivot.SetParent(rotor, false);
                    pivot.localRotation = Quaternion.Euler(0f, k * 120f, 0f);
                    Prim("Arm", PrimitiveType.Cube, pivot, new Vector3(0.45f, -0.01f, 0f),
                        new Vector3(0.5f, 0.035f, 0.11f), hubMat);
                    var blade = Prim("Paddle", PrimitiveType.Cube, pivot, new Vector3(1.2f, -0.02f, 0f),
                        new Vector3(1.4f, 0.014f, 0.3f), blades[k]);
                    blade.transform.localRotation = Quaternion.Euler(11f, 0f, 0f);
                    if (k == 0)
                    {
                        var tip = Prim("Tip", PrimitiveType.Cube, pivot, new Vector3(1.8f, -0.02f, 0f),
                            new Vector3(0.22f, 0.016f, 0.3f), tipMat);
                        tip.transform.localRotation = Quaternion.Euler(11f, 0f, 0f);
                    }
                }

                var spin = rotor.gameObject.AddComponent<CeilingFanSpin>();
                var so = new SerializedObject(spin);
                so.FindProperty("degreesPerSecond").floatValue = 240f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // The designer drum carrier (drum-carrier.glb) with an instruction card and a floating Touch button.
        // Starts hidden; the director reveals it once all four labels are correct.
        private static GameObject BuildCarrier(Transform env, PresentableArt art, Vector3 floorPos,
            out FloatingTouchButton button, out GameObject loadDrum)
        {
            if (Sc01UseReferenceHall)
                return BuildSc01Cart(env, art, floorPos, out button, out loadDrum);
            var root = new GameObject("DrumCarrier").transform;
            root.SetParent(env, false);
            root.SetPositionAndRotation(floorPos, Quaternion.Euler(0f, 180f, 0f));

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ArtRoot + "/3D/DrumCarrier.glb");
            if (asset != null)
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                model.transform.SetParent(root, false);
                var b = WorldBounds(model);
                model.transform.position += floorPos - new Vector3(b.center.x, b.min.y, b.center.z);
                foreach (var r in model.GetComponentsInChildren<Renderer>())
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }

                ColorCarrier(model);
                var nb = WorldBounds(model);
                AddSolidBox(root, "CarrierSolid", nb.center, new Vector3(nb.size.x, nb.size.y, nb.size.z));
            }
            else
            {
                Debug.LogWarning("[Presentable] DrumCarrier.glb missing");
            }

            // instruction card (EN + BN) above the carrier, always facing the user
            // near eye height and small enough to read in full from the TrolleyStand, about 1 m away
            var card = PresentableUi.WorldCanvas("CarrierCard", root, new Vector2(760f, 330f), 0.0007f, false, 60);
            card.transform.position = floorPos + new Vector3(0f, 1.75f, 0f);
            card.gameObject.AddComponent<YawBillboard>();
            var border = PresentableUi.Img(PresentableUi.Rect("Border", card.transform, Vector2.zero, Vector2.one),
                art.roundedSolid, new Color(0.3f, 0.78f, 1f, 1f));
            PresentableUi.Img(PresentableUi.Rect("Fill", card.transform, Vector2.zero, Vector2.one, new Vector2(6f, 6f),
                new Vector2(-6f, -6f)), art.roundedSolid, new Color(0.02f, 0.09f, 0.17f, 0.94f));
            var en = PresentableUi.Text("English", card.transform, new Vector2(0.05f, 0.5f), new Vector2(0.95f, 0.92f),
                "Load the correct drum onto the trolley for transfer", 42f, Color.white, bold: true, font: art.englishFont);
            en.enableAutoSizing = true;
            en.fontSizeMin = 28f;
            en.fontSizeMax = 42f;
            var bn = art.bnCarrier;
            var aspect = bn != null ? bn.rect.width / Mathf.Max(1f, bn.rect.height) : 4f;
            var bnH = Mathf.Min(120f, 640f / aspect);
            PresentableUi.BanglaLine("Bangla", card.transform, bn, new Vector2(0f, -85f), bnH, new Color(0.9f, 0.97f, 1f));
            PresentableUi.AlwaysOnTop(card);
            if (border == null)
                Debug.LogWarning("[Presentable] carrier card border missing");
            // client: no text floating above the trolley (the hint is spoken and subtitled instead)
            card.gameObject.SetActive(false);

            // floating Touch button in front of the handle
            var btnGo = new GameObject("CarrierTouchButton");
            btnGo.transform.SetParent(root, false);
            btnGo.transform.position = floorPos + new Vector3(-0.25f, 1.4f, -0.3f);
            button = btnGo.AddComponent<FloatingTouchButton>();
            SetRef(button, "art", art);
            var bso = new SerializedObject(button);
            bso.FindProperty("label").stringValue = "Touch";
            bso.ApplyModifiedPropertiesWithoutUndo();

            // full drum on the toe plate, leaning back against the frame (local +Z is the handle side)
            loadDrum = BuildLoadedDrum(root);
            // toe plate is the far side of the handles; lean the drum back toward the frame
            // between the camera and the frame, leaning back onto the toe plate so the side of the drum reads
            loadDrum.transform.position = root.position + new Vector3(0f, 0.5f, 0.18f);
            loadDrum.transform.rotation = Quaternion.Euler(-18f, root.eulerAngles.y, 0f);
            loadDrum.SetActive(false);

            root.gameObject.SetActive(false);
            return root.gameObject;
        }

        // Same drum model and Isopropanol label as the correct hero drum; pivot at the drum centre so the
        // director's lift tween keeps working. The label (+Z side) faces the user standing at TrolleyStand.
        private static GameObject BuildLoadedDrum(Transform root)
        {
            const float fit = 0.9f;
            var holder = new GameObject("LoadedDrum");
            holder.transform.SetParent(root, false);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ArtRoot + "/3D/Drum.glb");
            if (asset == null)
            {
                Debug.LogWarning("[Presentable] Drum.glb missing, loaded drum is empty");
                return holder;
            }

            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            model.transform.SetParent(holder.transform, false);
            model.transform.localScale *= ModelScale * fit;
            var b = WorldBounds(model);
            model.transform.position += holder.transform.position - b.center;
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            var labelTex = AssetDatabase.LoadAssetAtPath<Texture2D>(DesignerDir + "/Drum label/Isopropanol.png");
            var radius = Mathf.Min(b.extents.x, b.extents.z);
            var label = new GameObject("Label");
            label.transform.SetParent(holder.transform, false);
            label.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            label.transform.localScale = Vector3.one * ((radius + 0.004f) / 0.3f);
            label.AddComponent<MeshFilter>().sharedMesh = CurvedLabelMesh(0.3f, 0.36f);
            var lr = label.AddComponent<MeshRenderer>();
            lr.sharedMaterial = Mat("Label_4", Color.white, 0.35f, 0f, labelTex, null, false, true);
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return holder;
        }

        // Orange-gold frame, black handle and grips. The handle loop shares a submesh with the frame, so the
        // triangles above the handle height are moved to an extra submesh (mesh-local X is height in the glb).
        private static void ColorCarrier(GameObject model)
        {
            var gold = Mat("CarrierGold", new Color(0.95f, 0.5f, 0.05f), 0.5f, 0.55f);
            var black = Mat("CarrierBlack", new Color(0.03f, 0.03f, 0.035f), 0.45f, 0.35f);
            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>())
            {
                var mats = mr.sharedMaterials;
                var frameIdx = -1;
                for (var i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null)
                        continue;
                    if (mats[i].name == "Material_0")
                    {
                        mats[i] = gold;
                        frameIdx = i;
                    }
                    else if (mats[i].name == "Material.002")
                    {
                        mats[i] = black;
                    }
                }

                var mf = mr.GetComponent<MeshFilter>();
                if (frameIdx >= 0 && mf != null && mf.sharedMesh != null)
                {
                    var split = SplitHandle(mf.sharedMesh, frameIdx, 1.1f);
                    if (split != null)
                    {
                        mf.sharedMesh = split;
                        System.Array.Resize(ref mats, mats.Length + 1);
                        mats[mats.Length - 1] = black;
                    }
                }

                mr.sharedMaterials = mats;
            }
        }

        private static Mesh SplitHandle(Mesh src, int frameSub, float handleX)
        {
            if (!src.isReadable)
            {
                Debug.LogWarning("[Presentable] Carrier mesh not readable: handle stays frame colour");
                return null;
            }

            var copy = Object.Instantiate(src);
            copy.name = "CarrierSplit";
            var verts = src.vertices;
            var tris = src.GetTriangles(frameSub);
            var low = new List<int>();
            var high = new List<int>();
            for (var t = 0; t < tris.Length; t += 3)
            {
                var cx = (verts[tris[t]].x + verts[tris[t + 1]].x + verts[tris[t + 2]].x) / 3f;
                var dst = cx > handleX ? high : low;
                dst.Add(tris[t]);
                dst.Add(tris[t + 1]);
                dst.Add(tris[t + 2]);
            }

            copy.subMeshCount = src.subMeshCount + 1;
            for (var s = 0; s < src.subMeshCount; s++)
                copy.SetTriangles(s == frameSub ? low.ToArray() : src.GetTriangles(s), s);
            copy.SetTriangles(high.ToArray(), src.subMeshCount);
            var path = GenDir + "/Mesh_CarrierSplit.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(copy, path);
            return copy;
        }

        private static GameObject Prim(string name, PrimitiveType type, Transform parent, Vector3 localPos,
            Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        // ---------------------------------------------------------------- rig / hands

        private static GameObject BuildRig(PresentableArt art, out Transform leftController)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(XrOriginPrefabPath);
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            rig.name = "XR Origin (XR Rig)";

            var cam = rig.GetComponentInChildren<Camera>(true);
            cam.nearClipPlane = 0.03f;
            cam.gameObject.tag = "MainCamera";
            cam.gameObject.AddComponent<DeskCameraFallback>();

            // glove style (menu Chemical Safety/Presentable/Glove Style): 0 black original (default), 1 blue on the stock
            // hand, 2 blue on the smooth glove shape
            var style = EditorPrefs.GetInt(GloveStyleKey, 0);
            Material glove, cuff = null, sleeve = null;
            Mesh gloveL = null, gloveR = null;
            if (style == 0)
            {
                glove = Mat("NitrileGlove", new Color(0.07f, 0.075f, 0.085f), 0.62f);
            }
            else
            {
                // blue nitrile: glossy, with a fine crease detail map (the hand meshes have UVs)
                glove = TiledMat("GloveBlue", "GLOVE_Detail", new Vector2(style == 2 ? 1f : 3f, style == 2 ? 1f : 3f),
                    0.62f, 0f, new Color(0.14f, 0.5f, 0.95f));
                sleeve = Mat("LabSleeve", new Color(0.92f, 0.94f, 0.96f), 0.25f);
                if (style == 1)
                {
                    cuff = Mat("GloveCuff", new Color(0.06f, 0.26f, 0.62f), 0.55f);
                }
                else
                {
                    gloveL = GloveMeshImporter.Load(false);
                    gloveR = GloveMeshImporter.Load(true);
                }
            }
            leftController = FindDeep(rig.transform, "Left Controller");
            var right = FindDeep(rig.transform, "Right Controller");

            AddGlove(right, true, GlovedHandPose.Pose.Point, glove, cuff, sleeve, gloveR, "RightHand.fbx");
            AddGlove(leftController, false, GlovedHandPose.Pose.Hold, glove, cuff, sleeve, gloveL, "LeftHand.fbx");
            return rig;
        }

        private const string Sc01TrialMenu = "Chemical Safety/Presentable/Scenario 1 Bangla voice/Use trial recording";
        private const string Sc01OriginalMenu = "Chemical Safety/Presentable/Scenario 1 Bangla voice/Use original recording";

        [MenuItem(Sc01TrialMenu)]
        private static void UseSc01TrialVoice() => SetSc01TrialVoice(true);

        [MenuItem(Sc01OriginalMenu)]
        private static void UseSc01OriginalVoice() => SetSc01TrialVoice(false);

        [MenuItem(Sc01TrialMenu, true)]
        private static bool ValidateSc01TrialVoice() => MarkSc01VoiceMenu();

        [MenuItem(Sc01OriginalMenu, true)]
        private static bool ValidateSc01OriginalVoice() => MarkSc01VoiceMenu();

        private static bool MarkSc01VoiceMenu()
        {
            var on = Sc01TrialVoiceOn();
            Menu.SetChecked(Sc01TrialMenu, on);
            Menu.SetChecked(Sc01OriginalMenu, !on);
            return true;
        }

        private static bool Sc01TrialVoiceOn()
        {
            var art = AssetDatabase.LoadAssetAtPath<PresentableArt>(ArtRoot + "/PresentableArt.asset");
            return art == null || !art.useSc01OriginalVoice;
        }

        private static void SetSc01TrialVoice(bool trial)
        {
            var art = AssetDatabase.LoadAssetAtPath<PresentableArt>(ArtRoot + "/PresentableArt.asset");
            if (art == null)
            {
                Debug.LogWarning("[Presentable] PresentableArt asset is missing.");
                return;
            }

            art.useSc01OriginalVoice = !trial;
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            Debug.Log("[Presentable] Scenario 1 Bangla voice = " + (trial ? "trial recording" : "original"));
        }

        // Does not change useSc01OriginalVoice. A later scene build keeps whichever voice the user chose.
        private static void AssignSc01TrialClips(PresentableArt art)
        {
            void Keep(string file, System.Action<AudioClip> assign)
            {
                var path = "Assets/Art/Audio/VO/Sc01Trial/" + file;
                ConfigureVoiceImport(path);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null)
                    assign(clip);
            }

            Keep("VO_AssalamuAlaikum_bn.wav", c => art.trialSalam = c);
            Keep("VO_SC01_Instruction_bn.wav", c => art.trialInstruction = c);
            Keep("VO_ContinueHint_bn.wav", c => art.trialContinueHint = c);
            Keep("VO_Correct_bn.wav", c => art.trialCorrect = c);
            Keep("VO_Wrong_bn.wav", c => art.trialWrong = c);
            Keep("VO_PickLabel_bn.wav", c => art.trialPickLabel = c);
            Keep("VO_WrongLabel_bn.wav", c => art.trialWrongLabel = c);
            Keep("VO_Carrier_bn.wav", c => art.trialCarrier = c);
            Keep("VO_Sc01Complete_bn.wav", c => art.trialSc01CompleteBn = c);
        }

        private const string GloveStyleKey = "PresentableGloveStyle";

        [MenuItem("Chemical Safety/Presentable/Glove Style/1 Black (original, default)")]
        private static void GloveStyleBlack() => SetGloveStyle(0);

        [MenuItem("Chemical Safety/Presentable/Glove Style/2 Blue on the stock hand")]
        private static void GloveStyleBlueStock() => SetGloveStyle(1);

        [MenuItem("Chemical Safety/Presentable/Glove Style/3 Blue smooth glove shape")]
        private static void GloveStyleBlueShape() => SetGloveStyle(2);

        private static void SetGloveStyle(int style)
        {
            EditorPrefs.SetInt(GloveStyleKey, style);
            Debug.Log("[Presentable] Glove style " + style + ", rebuilding the scene");
            Build();
        }

        private static void AddGlove(Transform controller, bool isRight, GlovedHandPose.Pose pose, Material glove,
            Material cuff, Material sleeve, Mesh gloveMesh, string model)
        {
            if (controller == null)
                return;

            var hand = controller.gameObject.AddComponent<GlovedHandPose>();
            var so = new SerializedObject(hand);
            so.FindProperty("handModel").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(HandsDir + "/" + model);
            so.FindProperty("gloveMaterial").objectReferenceValue = glove;
            so.FindProperty("cuffMaterial").objectReferenceValue = cuff;
            so.FindProperty("sleeveMaterial").objectReferenceValue = sleeve;
            so.FindProperty("gloveMesh").objectReferenceValue = gloveMesh;
            so.FindProperty("isRight").boolValue = isRight;
            so.FindProperty("pose").enumValueIndex = (int)pose;
            var poke = FindDeep(controller, "Poke Point");
            so.FindProperty("pokePoint").objectReferenceValue = isRight ? poke : null;
            var visual = FindDeep(controller, (isRight ? "Right" : "Left") + " Controller Visual");
            so.FindProperty("controllerVisualToHide").objectReferenceValue = visual != null ? visual.gameObject : null;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- helpers

        private static FloorHotspot Hotspot(string name, Transform parent, PresentableArt art, Vector3 pos)
        {
            var go = Child(name, parent);
            go.transform.position = pos;
            var col = go.AddComponent<CapsuleCollider>();
            col.isTrigger = true;
            col.radius = 0.45f;
            col.height = 2.2f;
            col.center = new Vector3(0f, 1.1f, 0f);
            go.AddComponent<XRSimpleInteractable>();
            var hs = go.AddComponent<FloorHotspot>();
            SetRef(hs, "art", art);
            return hs;
        }

        private static GameObject PlaceModel(string rel, string name, Transform parent, Vector3 floorPos, float yaw)
        {
            return PlaceModel(rel, name, parent, floorPos, yaw, out _, out _);
        }

        /// <summary>Instantiates a .glb at real-world scale with its bottom-centre on floorPos.</summary>
        private static GameObject PlaceModel(string rel, string name, Transform parent, Vector3 floorPos, float yaw,
            out float radius, out float height)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, true);
            root.transform.SetPositionAndRotation(floorPos, Quaternion.Euler(0f, yaw, 0f));

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ArtRoot + "/" + rel + ".glb");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            model.transform.SetParent(root.transform, false);
            model.transform.localScale *= ModelScale;

            var b = WorldBounds(model);
            var offset = floorPos - new Vector3(b.center.x, b.min.y, b.center.z);
            model.transform.position += offset;
            radius = Mathf.Min(b.extents.x, b.extents.z);
            height = b.size.y;
            return root;
        }

        private static float FindBottomSurface(GameObject rack, float rackZ)
        {
            var temp = new List<MeshCollider>();
            foreach (var mf in rack.GetComponentsInChildren<MeshFilter>())
            {
                var mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                temp.Add(mc);
            }

            Physics.SyncTransforms();
            var best = 0f;
            foreach (var x in new[] { -0.9f, -0.3f, 0.3f, 0.9f })
            {
                foreach (var dz in new[] { -0.15f, 0f, 0.15f })
                {
                    if (Physics.Raycast(new Vector3(x, 0.8f, rackZ + dz), Vector3.down, out var hit, 0.8f) &&
                        hit.point.y < 0.45f)
                        best = Mathf.Max(best, hit.point.y);
                }
            }

            foreach (var mc in temp)
                Object.DestroyImmediate(mc);
            return best;
        }

        private static Mesh CurvedLabelMesh(float radius, float width)
        {
            var path = GenDir + "/Mesh_DrumLabel.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = "DrumLabel" };
                AssetDatabase.CreateAsset(mesh, path);
            }

            const int seg = 12;
            var arc = width / radius;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var normals = new List<Vector3>();
            var tris = new List<int>();
            for (var i = 0; i <= seg; i++)
            {
                var u = i / (float)seg;
                var a = (u - 0.5f) * arc;
                var n = new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a));
                for (var j = 0; j <= 1; j++)
                {
                    verts.Add(n * radius + Vector3.up * ((j - 0.5f) * width));
                    uvs.Add(new Vector2(u, j));
                    normals.Add(n);
                }
            }

            for (var i = 0; i < seg; i++)
            {
                var v00 = i * 2;
                var v01 = v00 + 1;
                var v10 = v00 + 2;
                var v11 = v00 + 3;
                tris.AddRange(new[] { v00, v01, v11, v00, v11, v10 });
            }

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetNormals(normals);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static Bounds WorldBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0)
                return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs)
                b.Encapsulate(r.bounds);
            return b;
        }

        private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat,
            bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!collider)
                Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static Transform Marker(string name, Transform parent, Vector3 pos, float yaw)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, true);
            t.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            return t;
        }

        private static GameObject Child(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                    return t;
            }

            return null;
        }
    }
}
#endif
