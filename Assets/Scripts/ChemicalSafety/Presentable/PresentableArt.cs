using TMPro;
using UnityEngine;

namespace ChemicalSafety.Presentable
{
    /// <summary>
    /// All sprites / clips / fonts used by the Presentable demo, assigned by PresentableSceneBuilder.
    /// </summary>
    [CreateAssetMenu(menuName = "Chemical Safety/Presentable Art", fileName = "PresentableArt")]
    public sealed class PresentableArt : ScriptableObject
    {
        [Header("FX")]
        public Sprite ring;
        public Sprite ringDashed;
        public Sprite radialGlow;
        public Sprite beam;
        public Sprite arrowDown;

        [Header("Icons")]
        public Sprite speaker;
        public Sprite check;
        public Sprite cross;
        public Sprite circle;
        public Sprite dot;
        public Sprite iconGhs;
        public Sprite iconSds;
        public Sprite iconTouch;

        [Header("Frames (white, tint in code)")]
        public Sprite roundedPanel;
        public Sprite roundedSolid;
        public Sprite softGlow;
        public Sprite popupFrame;
        public Sprite answerBox;
        public Sprite pop02;
        public Sprite button;
        [Tooltip("Designed frames. Green opens on a right answer, red on a wrong answer.")]
        public Sprite frameCorrect;
        public Sprite frameWrong;
        public Sprite frameWide;
        public Sprite optionBar;
        public Sprite optionBarHot;

        [Header("MCQ client design (Scenarios 1-12); used only by PresentableMcqPanel / Sc12Assessment, nothing shared")]
        public Sprite mcqFrame;
        public Sprite mcqBoxBlue;
        public Sprite mcqBoxGreen;
        public Sprite mcqBoxRed;
        public Sprite mcqTick;
        public Sprite mcqCross;
        [Header("Red variants (generated from the designer frames)")]
        public Sprite popupFrameRed;
        public Sprite answerBoxRed;
        public Sprite buttonRed;

        [Header("Drum thumbnails")]
        [Tooltip("Blank drum body; label sprites are layered on top.")]
        public Sprite thumbNoLabel;
        public Sprite labelFaded;
        public Sprite labelMethanol;
        public Sprite labelIsopropanol;

        [Header("Props")]
        public Sprite sdsClipboard;
        public Sprite sdsSc02;
        public Sprite chartSc02;
        public Sprite sdsSc03;
        public Sprite sdsSc04;
        public Sprite sdsSc05;
        [Tooltip("Enlarged drum label shown inside the scan frame (SC03).")]
        public Sprite sc03Label;
        [Tooltip("White corner brackets for the Selected Label scan (SC03).")]
        public Sprite scanFrame;
        [Tooltip("Thin glowing gold ring for the SC03 inspection.")]
        public Sprite ringThin;

        [Header("Scenario 1 glass instruction card (client reference)")]
        public Sprite glassPanel;
        public Sprite glassButton;
        public Sprite glassDivider;

        [Header("Scenario 5 hologram cards")]
        public Sprite holoPanel;
        public Sprite holoButton;
        public Sprite holoButtonPrimary;
        public Sprite iconBack;
        public Sprite iconNext;
        public Sprite iconClose;
        public Sprite iconSpeaker;
        [Tooltip("Upright line-art picture of each respirator: N95, half-face, surgical, full-face.")]
        public Sprite[] maskIcons = new Sprite[4];

        [Header("Bangla text (pre-shaped images)")]
        public Sprite bnSalam;
        public Sprite bnWelcomeSub;
        public Sprite bnInstructionSub;
        public Sprite bnInstructionPanel;
        public Sprite bnStandHere;
        [Tooltip("Stand Here badge (English + Bangla) over the floor marker.")]
        public Sprite standBadge;
        public Sprite bnCorrectSub;
        public Sprite bnWrongSub;
        public Sprite bnClipboardHint;
        public Sprite bnZoomHint;
        public Sprite bnNextZone;
        public Sprite bnPickLabel;
        public Sprite bnWrongLabel;
        public Sprite bnContinueHint;
        public Sprite bnTouchDrum;
        public Sprite bnCarrier;
        public Sprite bnSc02Instruction;
        public Sprite bnSc02InstructionPanel;
        public Sprite bnSc03InstructionPanel;
        public Sprite bnSc03Touch;
        public Sprite bnSc04InstructionPanel;
        public Sprite bnSc05InstructionPanel;
        public Sprite sdsSc06;
        [Tooltip("Scenario 4 GLOVE PROPERTIES card icons: glove outline, material, rating, permeation time.")]
        public Sprite gloveCardGlove;
        public Sprite gloveCardMaterial;
        public Sprite gloveCardRating;
        public Sprite gloveCardTime;
        public Sprite gatePanel;
        public Sprite gateButton;
        public Sprite gateButtonPrimary;
        public Sprite bnSc06InstructionPanel;
        public Sprite bnSc06HoodHint;
        public Sprite bnSc06JugHint;
        public Sprite bnSc06SashHint;
        public Sprite bnSc06PourHint;
        public Sprite bnSc06HoodWarn;
        public Sprite bnSc06CapHint;

        [Header("Voice")]
        public AudioClip voSalam;
        public AudioClip voInstruction;
        public AudioClip voCorrect;
        public AudioClip voWrong;
        [Tooltip("VO_PickLabel_bn.mp3 - drop the clip here if it is added after the scene build.")]
        public AudioClip voPickLabel;
        [Tooltip("VO_ContinueHint_bn.mp3 - played when the Continue button appears.")]
        public AudioClip voContinueHint;
        public AudioClip voTouchDrum;
        public AudioClip voCarrier;
        public AudioClip voSc01CompleteBn;
        public AudioClip voSc01CompleteEn;
        [Tooltip("VO_Sc01WrongNext_bn / _en.mp3 - wrong answer in Scenario 1: reasons are shown, click NEXT to go on.")]
        public AudioClip voSc01WrongNextBn;
        public AudioClip voSc01WrongNextEn;
        [Tooltip("VO_AnswerWrongSee_bn.mp3 (+ English twin in Resources/VoEn): wrong answer when the reasons are shown and the scenario goes on (Scenario 2, questions 1-5).")]
        public AudioClip voAnswerWrongSee;
        [Tooltip("VO_Sc04..09WrongNext_bn.mp3 (index = scenario number; English twins in Resources/VoEn): wrong answer on the ray (inline reveal, no retry): read the reasons, click NEXT to go to the next scenario.")]
        public AudioClip[] voWrongNextBn = new AudioClip[13];
        [Tooltip("VO_Sc02WrongNext_bn / _en.mp3 - wrong answer on the last Scenario 2 question: reasons shown, click NEXT.")]
        public AudioClip voSc02WrongNextBn;
        public AudioClip voSc02WrongNextEn;
        [Tooltip("VO_Sc03WrongNext_bn / _en.mp3 - wrong answer in Scenario 3 on the ray: reasons shown, click NEXT.")]
        public AudioClip voSc03WrongNextBn;
        public AudioClip voSc03WrongNextEn;
        [Tooltip("VO_Sc03Protocol_bn.mp3 (+ English twin in Resources/VoEn): the emergency protocol narration of the right answer.")]
        public AudioClip voSc03Protocol;
        [Tooltip("Scenario 2: transparent picture of each container (builder order), rendered from the 3D model at scene build.")]
        public Sprite[] sc02ChemIcons;
        public AudioClip voSc02Instruction;
        public AudioClip voSc02CompleteBn;
        public AudioClip voSc02PlaceHint;
        public AudioClip voSc02Decision;
        public AudioClip voSc02Inspect;
        public AudioClip voSc02Pick;
        public AudioClip voSc02Dest;
        public AudioClip voSc02CompleteEn;
        public AudioClip voSc03Instruction;
        public AudioClip voSc03Touch;
        public AudioClip voSc03Inspect;
        public AudioClip voSc03Wrong;
        public AudioClip voSc03CompleteBn;
        public AudioClip voSc03CompleteEn;
        public AudioClip voSc04Instruction;
        [Tooltip("Bangla voice while each glove's properties show (cotton, nitrile, neoprene) and on the inspection-complete card.")]
        public AudioClip[] voSc04Glove = new AudioClip[3];
        public AudioClip voSc04Gate;
        public AudioClip voSc05Gate;
        public AudioClip voSc04CompleteBn;
        public AudioClip voSc04CompleteEn;
        public AudioClip voSc05Instruction;
        [Tooltip("Bangla voice when a respirator is opened: N95, half-face, surgical, full-face (Sc05Content order).")]
        public AudioClip[] voSc05Mask = new AudioClip[4];
        public AudioClip voSc05CompleteBn;
        public AudioClip voSc05CompleteEn;
        public AudioClip voSc06Instruction;
        public AudioClip voSc06Hood;
        public AudioClip voSc06HoodOn;
        public AudioClip voSc06HoodWarn;
        public AudioClip voSc06Jug;
        public AudioClip voSc06Cap;
        public AudioClip voSc06Sash;
        public AudioClip voSc06Pour;
        public AudioClip voSc06Gate;
        public AudioClip voSc06AutoHood;
        public AudioClip voSc06AutoFan;
        public AudioClip voSc06AutoMove;
        public AudioClip voSc06AutoPour;
        public AudioClip voSc06CompleteBn;
        public AudioClip voSc06CompleteEn;
        [Header("Scenario 7")]
        public Sprite sdsSc07;
        public Sprite bnSc07InstructionPanel;
        public Sprite extIconExtinguisher;
        public Sprite extIconFlammable;
        public Sprite extBadgeBc;
        public AudioClip voSc07Instruction;
        [Tooltip("Water, CO2, ABC: what the extinguisher is and what it is for.")]
        public AudioClip[] voSc07Ext = new AudioClip[3];
        public AudioClip voSc07Gate;
        public AudioClip voSc07Hero;
        public AudioClip voSc07CompleteBn;
        public AudioClip voSc07CompleteEn;
        [Header("Scenario 8")]
        public Sprite sdsSc08;
        public Sprite bnSc08InstructionPanel;
        public Sprite bnSc08PpeHint;
        public Sprite bnSc08TrayHint;
        public Sprite bnSc08SashHint;
        public Sprite bnSc08MixHint;
        public AudioClip voSc08Instruction;
        public AudioClip voSc08Ppe;
        public AudioClip voSc08PpeDone;
        public AudioClip voSc08Hood;
        public AudioClip voSc08HoodOn;
        public AudioClip voSc08Sash;
        public AudioClip voSc08HoodWarn;
        public AudioClip voSc08Mix;
        public AudioClip voSc08Gate;
        public AudioClip voSc08AutoPpe;
        public AudioClip voSc08AutoWater;
        public AudioClip voSc08AutoAcid;
        public AudioClip voSc08GatePrev;
        public AudioClip voSc08CompleteBn;
        public AudioClip voSc08CompleteEn;
        public Sprite sdsSc09;
        public Sprite holoSc09;
        public Sprite holoSc09Bn;
        public Sprite bnSc09InstructionPanel;
        public Sprite bnSc09SpillInstruction;
        public Sprite bnSc09FlaskHint;
        public Sprite bnSc09WalkHint;
        public Sprite bnSc09PushHint;
        public Sprite bnSc09FlushHint;
        public AudioClip voSc09Instruction;
        public AudioClip voSc09Flask;
        public AudioClip voSc09Spill;
        public AudioClip voSc09Sds;
        public AudioClip voSc09Walk;
        public AudioClip voSc09Push;
        public AudioClip voSc09Flush;
        public AudioClip voSc09Gate;
        public AudioClip voSc09CompleteBn;
        public AudioClip voSc09CompleteEn;
        // Scenario 9 on the controller ray (automatic flow in the factory room)
        public Sprite bnSc09RayInstructionPanel;
        public Sprite bnSc09RaySpill;
        public AudioClip voSc09RayInstruction;
        public AudioClip voSc09RaySpill;
        public AudioClip voSc09RayWalk;
        public AudioClip voSc09RayPush;
        public AudioClip voSc09RayBack;
        public AudioClip voSc09RayGate;
        // Scenario 10 on the controller ray (automatic flow in the factory room)
        public Sprite bnSc10RayInstructionPanel;
        public AudioClip voSc10RayInstruction;
        public AudioClip voSc10RayLook;
        public AudioClip voSc10RayPpe;
        public AudioClip voSc10RayKit;
        public AudioClip voSc10RayContain;
        public AudioClip voSc10RayNeutralize;
        public AudioClip voSc10RayAbsorb;
        public AudioClip voSc10RayClean;
        public AudioClip voSc10RayDispose;
        public AudioClip voSc10RayGate;
        public Sprite sdsSc10;
        public Sprite iconSc10Contain;
        public Sprite iconSc10Neutralize;
        public Sprite iconSc10Absorb;
        public Sprite iconSc10Clean;
        public Sprite iconSc10Dispose;
        public Sprite bnSc10InstructionPanel;
        public Sprite bnSc10SdsHint;
        public Sprite bnSc10PpeHint;
        public Sprite bnSc10VentHint;
        public Sprite bnSc10KitHint;
        public Sprite bnSc10CollectHint;
        public Sprite bnSc10ContainHint;
        public Sprite bnSc10NeutralizeHint;
        public Sprite bnSc10AbsorbHint;
        public Sprite bnSc10CleanHint;
        public Sprite bnSc10DisposeHint;
        public AudioClip voSc10Instruction;
        public AudioClip voSc10Sds;
        public AudioClip voSc10Ppe;
        public AudioClip voSc10Vent;
        public AudioClip voSc10Kit;
        public AudioClip voSc10Collect;
        public AudioClip voSc10Contain;
        public AudioClip voSc10Neutralize;
        public AudioClip voSc10Absorb;
        public AudioClip voSc10Clean;
        public AudioClip voSc10Dispose;
        public AudioClip voSc10Gate;
        public AudioClip voSc10CompleteBn;
        public AudioClip voSc10CompleteEn;

        [Header("Scenario 11 (gas cylinder leak)")]
        public Sprite sdsSc11;
        public Sprite iconSc11Siren;
        public Sprite iconSc11Call;
        public AudioClip voSc11Instruction;
        public AudioClip voSc11Sds;
        public AudioClip voSc11Alarm;
        public AudioClip voSc11Evacuate;
        public AudioClip voSc11Call;
        public Sprite minimapSc11;
        public Sprite bnSc11InstructionPanel;
        public AudioClip voSc11RadioPlayer1;
        public AudioClip voSc11RadioPlayer3;
        public AudioClip voSc11RadioReply1;
        public AudioClip voSc11RadioPlayer;
        public AudioClip voSc11RadioReply;
        public AudioClip voSc11Gate;
        public AudioClip voSc11CompleteBn;
        public AudioClip voSc11CompleteEn;
        [Header("Scenario 11 on the controller ray (chlorine yard)")]
        public Sprite bnSc11RayInstructionPanel;
        public AudioClip voSc11RayInstruction;
        public AudioClip voSc11RayAlarm;
        public AudioClip voSc11RayEvacuate;
        public AudioClip voSc11RayCall;
        [Header("Scenario 12 (PPE donning station)")]
        public Sprite sdsSc12;
        public Sprite bnSc12InstructionPanel;
        public Sprite bnSc12RayInstructionPanel;
        public Sprite bnSc19RayInstructionPanel;
        public Sprite bnSc20RayInstructionPanel;
        public Sprite bnSc21RayInstructionPanel;
        public Sprite bnSc22RayInstructionPanel;
        public AudioClip voSc12RayInstruction;
        [Tooltip("Goggles, gloves, respirator, apron cut-outs (selection panel / review hologram)")]
        public Sprite[] iconSc12Ppe = new Sprite[4];
        public Sprite operatorSc12;
        [Tooltip("Sc12_PaneGlass, Sc12_PaneDark, Sc12_Row, Sc12_Pill (9-slice hologram plates of the review card)")]
        public Sprite[] uiSc12 = new Sprite[4];
        public AudioClip voSc12Instruction;
        public AudioClip voSc12Sds;
        public AudioClip voSc12Stand;
        [Tooltip("One prompt per pick round: goggles, gloves, respirator, apron")]
        public AudioClip[] voSc12Pick = new AudioClip[4];
        public AudioClip voSc12Right;
        public AudioClip voSc12Wrong;
        public AudioClip voSc12Review;
        public AudioClip voSc12Gate;
        public AudioClip voSc12CompleteBn;
        public AudioClip voSc12CompleteEn;
        [Tooltip("VO_WrongLabel_bn.mp3")]
        public AudioClip voWrongLabel;

        [Header("Scenario 1 trial voice")]
        [Tooltip("Scenario 1 plays the previous Bangla recordings. Leave this off to hear the trial recordings. Other scenarios always use their own slots.")]
        public bool useSc01OriginalVoice;
        public AudioClip trialSalam;
        public AudioClip trialInstruction;
        public AudioClip trialContinueHint;
        public AudioClip trialCorrect;
        public AudioClip trialWrong;
        public AudioClip trialPickLabel;
        public AudioClip trialWrongLabel;
        public AudioClip trialCarrier;
        public AudioClip trialSc01CompleteBn;

        [Header("Artist Bangla voice (test)")]
        [Tooltip("On = login salam (Bangla + English) and the Scenario 1 instruction play the artist's recordings. Off = previous voices. Missing clip = previous voice.")]
        public bool useArtistVoice;
        [Tooltip("Bangla clips only. English voice-overs are never replaced.")]
        public AudioClip artistSalamBn;
        public AudioClip artistSc01Instruction;
        public AudioClip artistSc01Complete;
        public AudioClip artistSc01WrongNext;
        // Scenario 1 (2026-11-18): the question is read aloud, and each answer is explained (right / wrong) before the NEXT line
        public AudioClip artistSc01Question;
        public AudioClip artistSc01RightWhy;
        public AudioClip artistSc01WrongWhy;
        // Scenario 2 (2026-11-18): each of the six questions is read aloud; right / wrong explanations are common to all six
        public AudioClip[] artistSc02Question;
        public AudioClip artistSc02RightWhy;
        public AudioClip artistSc02WrongWhy;
        // Scenario 3 (2026-11-18): question read aloud, right / wrong explanations
        public AudioClip artistSc03Question;
        public AudioClip artistSc03RightWhy;
        public AudioClip artistSc03WrongWhy;
        // Scenario 4 (2026-11-18)
        public AudioClip artistSc04Question;
        public AudioClip artistSc04RightWhy;
        public AudioClip artistSc04WrongWhy;
        public AudioClip artistSc05Question;
        public AudioClip artistSc05RightWhy;
        public AudioClip artistSc05WrongWhy;
        public AudioClip artistSc06Question;
        public AudioClip artistSc06RightWhy;
        public AudioClip artistSc06WrongWhy;
        public AudioClip artistSc07Question;
        public AudioClip artistSc07RightWhy;
        public AudioClip artistSc07WrongWhy;
        public AudioClip artistSc08Question;
        public AudioClip artistSc08RightWhy;
        public AudioClip artistSc08WrongWhy;
        public AudioClip artistSc09Question;
        public AudioClip artistSc09RightWhy;
        public AudioClip artistSc09WrongWhy;
        public AudioClip artistSc10Question;
        public AudioClip artistSc10RightWhy;
        public AudioClip artistSc10WrongWhy;
        public AudioClip artistSc11Question;
        public AudioClip artistSc11RightWhy;
        public AudioClip artistSc11WrongWhy;
        public AudioClip artistSc12Question;
        public AudioClip artistSc12RightWhy;
        public AudioClip artistSc12WrongWhy;
        public AudioClip artistContinueHint;
        public AudioClip artistCorrect;
        public AudioClip artistWrong;
        [Tooltip("Scenario 1 Bangla card text and subtitle for the artist's instruction script")]
        public Sprite artistBnInstructionPanel;
        public Sprite artistBnInstructionSub;
        [Tooltip("Every artist clip (Scenarios 1-8). In Bangla mode a clip with the same name as an original is played instead of it.")]
        public AudioClip[] artistClips;
        [Tooltip("Index = scenario number (2-8): Bangla instruction card text of the artist's script")]
        public Sprite[] artistBnInstructionCards = new Sprite[9];

        [Header("Fonts")]
        public TMP_FontAsset englishFont;
    }
}
