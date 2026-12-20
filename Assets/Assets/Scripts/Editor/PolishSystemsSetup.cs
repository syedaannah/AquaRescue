using System.IO;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// One-click editor builder for Cinemachine 3 camera + impulse shake,
// Result & Coin Animator Controllers + UiAnimatorDriver, and PoolManager + pooled prefabs.
public static class PolishSystemsSetup
{
    const string AnimationsFolder = "Assets/Animations";
    const string PrefabsFolder = "Assets/Prefabs";
    const string ResultCtrlPath = "Assets/Animations/LevelResultPanel.controller";
    const string CoinCtrlPath = "Assets/Animations/CoinPulse.controller";
    const string PopPrefabPath = "Assets/Prefabs/PopText.prefab";
    const string BurstPrefabPath = "Assets/Prefabs/BurstParticle.prefab";
    const string PoolPrefabPath = "Assets/Prefabs/PoolManager.prefab";
    const string DebrisPrefabPath = "Assets/Prefabs/Obstacle_Debris.prefab";

    [MenuItem("Aqua Rescue/Setup Cinemachine, Animations & Pooling")]
    public static void Build()
    {
        EnsureFolder("Assets", "Animations");
        EnsureFolder("Assets", "Prefabs");

        SetupCinemachine();
        SetupResultAnimator();
        SetupCoinPulseAnimator();
        SetupPoolManager();

        AssetDatabase.SaveAssets();
        var activeScene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Debug.Log("Cinemachine 3, Animator Controllers (Hidden/SlideIn/Idle + CoinPulse), and PoolManager setup complete!");
    }

    static void SetupCinemachine()
    {
        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            Debug.LogWarning("PolishSystemsSetup: No MainCamera found.");
            return;
        }

        if (mainCam.GetComponent<CinemachineBrain>() == null)
            Undo.AddComponent<CinemachineBrain>(mainCam.gameObject);

        // Fixed CinemachineCamera sharing the exact framing of MainCamera + ImpulseListener to receive shake.
        var existingCam = Object.FindFirstObjectByType<CinemachineCamera>(FindObjectsInactive.Include);
        CinemachineCamera vcam;
        if (existingCam == null)
        {
            var camGo = new GameObject("FixedGameCamera");
            camGo.transform.position = mainCam.transform.position;
            camGo.transform.rotation = mainCam.transform.rotation;
            vcam = camGo.AddComponent<CinemachineCamera>();
            vcam.Lens.FieldOfView = mainCam.fieldOfView;
            vcam.Priority = 10;
        }
        else
        {
            vcam = existingCam;
        }

        if (vcam.GetComponent<CinemachineImpulseListener>() == null)
            vcam.gameObject.AddComponent<CinemachineImpulseListener>();

        var fb = Object.FindFirstObjectByType<Feedback>(FindObjectsInactive.Include);
        if (fb != null)
        {
            var impulse = fb.GetComponent<CinemachineImpulseSource>();
            if (impulse == null)
                impulse = Undo.AddComponent<CinemachineImpulseSource>(fb.gameObject);

            Undo.RecordObject(fb, "Wire CinemachineImpulseSource");
            fb.impulseSource = impulse;
            fb.camTransform = mainCam.transform;
            EditorUtility.SetDirty(fb);
        }
    }

    static void SetupResultAnimator()
    {
        var resultCtrl = BuildResultController();
        var gm = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
        if (gm == null || gm.resultPanel == null) return;

        Transform card = gm.resultPanel.transform.Find("Card") ?? gm.resultPanel.transform;
        var anim = card.GetComponent<Animator>();
        if (anim == null) anim = Undo.AddComponent<Animator>(card.gameObject);
        anim.runtimeAnimatorController = resultCtrl;
        anim.updateMode = AnimatorUpdateMode.UnscaledTime;

        var driver = card.GetComponent<UiAnimatorDriver>();
        if (driver == null) driver = Undo.AddComponent<UiAnimatorDriver>(card.gameObject);
        driver.showTrigger = "Show";
        driver.hideTrigger = "Hide";

        EditorUtility.SetDirty(anim);
        EditorUtility.SetDirty(driver);
        if (PrefabUtility.IsPartOfPrefabInstance(gm.resultPanel))
            PrefabUtility.ApplyPrefabInstance(gm.resultPanel, InteractionMode.UserAction);
    }

    static AnimatorController BuildResultController()
    {
        if (File.Exists(ResultCtrlPath))
            AssetDatabase.DeleteAsset(ResultCtrlPath);

        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ResultCtrlPath);
        ctrl.AddParameter("Show", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Hide", AnimatorControllerParameterType.Trigger);

        // Clip 1: Hidden (scaled down & offset below)
        var hiddenClip = new AnimationClip { name = "Result_Hidden" };
        hiddenClip.SetCurve("", typeof(Transform), "localScale.x", AnimationCurve.Constant(0f, 0.1f, 0.85f));
        hiddenClip.SetCurve("", typeof(Transform), "localScale.y", AnimationCurve.Constant(0f, 0.1f, 0.85f));
        hiddenClip.SetCurve("", typeof(Transform), "localScale.z", AnimationCurve.Constant(0f, 0.1f, 1f));
        hiddenClip.SetCurve("", typeof(RectTransform), "m_AnchoredPosition.y", AnimationCurve.Constant(0f, 0.1f, -260f));
        AssetDatabase.AddObjectToAsset(hiddenClip, ctrl);

        // Clip 2: SlideIn (0.35s smooth ease-out overshoot into center)
        var slideClip = new AnimationClip { name = "Result_SlideIn" };
        slideClip.SetCurve("", typeof(Transform), "localScale.x", EaseCurve(0f, 0.85f, 0.35f, 1f));
        slideClip.SetCurve("", typeof(Transform), "localScale.y", EaseCurve(0f, 0.85f, 0.35f, 1f));
        slideClip.SetCurve("", typeof(Transform), "localScale.z", AnimationCurve.Constant(0f, 0.35f, 1f));
        var yCurve = new AnimationCurve(
            new Keyframe(0f, -260f, 0f, 1400f),
            new Keyframe(0.26f, 18f, 0f, 0f),
            new Keyframe(0.35f, 0f, 0f, 0f));
        slideClip.SetCurve("", typeof(RectTransform), "m_AnchoredPosition.y", yCurve);
        AssetDatabase.AddObjectToAsset(slideClip, ctrl);

        // Clip 3: Idle (settled cleanly at center)
        var idleClip = new AnimationClip { name = "Result_Idle" };
        idleClip.SetCurve("", typeof(Transform), "localScale.x", AnimationCurve.Constant(0f, 0.1f, 1f));
        idleClip.SetCurve("", typeof(Transform), "localScale.y", AnimationCurve.Constant(0f, 0.1f, 1f));
        idleClip.SetCurve("", typeof(Transform), "localScale.z", AnimationCurve.Constant(0f, 0.1f, 1f));
        idleClip.SetCurve("", typeof(RectTransform), "m_AnchoredPosition.y", AnimationCurve.Constant(0f, 0.1f, 0f));
        AssetDatabase.AddObjectToAsset(idleClip, ctrl);

        var sm = ctrl.layers[0].stateMachine;
        var stHidden = sm.AddState("Hidden");
        stHidden.motion = hiddenClip;
        var stSlideIn = sm.AddState("SlideIn");
        stSlideIn.motion = slideClip;
        var stIdle = sm.AddState("Idle");
        stIdle.motion = idleClip;
        sm.defaultState = stHidden;

        var toSlide = stHidden.AddTransition(stSlideIn);
        toSlide.AddCondition(AnimatorConditionMode.If, 0, "Show");
        toSlide.hasExitTime = false;
        toSlide.duration = 0.02f;

        var toIdle = stSlideIn.AddTransition(stIdle);
        toIdle.hasExitTime = true;
        toIdle.exitTime = 1f;
        toIdle.duration = 0.05f;

        var idleToHide = stIdle.AddTransition(stHidden);
        idleToHide.AddCondition(AnimatorConditionMode.If, 0, "Hide");
        idleToHide.hasExitTime = false;
        idleToHide.duration = 0.05f;

        var slideToHide = stSlideIn.AddTransition(stHidden);
        slideToHide.AddCondition(AnimatorConditionMode.If, 0, "Hide");
        slideToHide.hasExitTime = false;
        slideToHide.duration = 0.05f;

        return ctrl;
    }

    static void SetupCoinPulseAnimator()
    {
        var coinCtrl = BuildCoinPulseController();
        var hud = Object.FindFirstObjectByType<TopHudBar>(FindObjectsInactive.Include);
        if (hud == null || hud.coinsText == null) return;

        var target = hud.coinsText.gameObject;
        var anim = target.GetComponent<Animator>();
        if (anim == null) anim = Undo.AddComponent<Animator>(target);
        anim.runtimeAnimatorController = coinCtrl;
        anim.updateMode = AnimatorUpdateMode.UnscaledTime;

        var driver = target.GetComponent<UiAnimatorDriver>();
        if (driver == null) driver = Undo.AddComponent<UiAnimatorDriver>(target);
        driver.pulseTrigger = "Pulse";

        Undo.RecordObject(hud, "Wire Coins Pulse Animator");
        hud.coinsPulseAnimator = driver;
        EditorUtility.SetDirty(hud);
        EditorUtility.SetDirty(anim);
        EditorUtility.SetDirty(driver);

        if (PrefabUtility.IsPartOfPrefabInstance(hud.gameObject))
            PrefabUtility.ApplyPrefabInstance(hud.gameObject, InteractionMode.UserAction);
    }

    static AnimatorController BuildCoinPulseController()
    {
        if (File.Exists(CoinCtrlPath))
            AssetDatabase.DeleteAsset(CoinCtrlPath);

        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(CoinCtrlPath);
        ctrl.AddParameter("Pulse", AnimatorControllerParameterType.Trigger);

        var idleClip = new AnimationClip { name = "Coin_Idle" };
        idleClip.SetCurve("", typeof(Transform), "localScale.x", AnimationCurve.Constant(0f, 0.1f, 1f));
        idleClip.SetCurve("", typeof(Transform), "localScale.y", AnimationCurve.Constant(0f, 0.1f, 1f));
        idleClip.SetCurve("", typeof(Transform), "localScale.z", AnimationCurve.Constant(0f, 0.1f, 1f));
        AssetDatabase.AddObjectToAsset(idleClip, ctrl);

        var pulseClip = new AnimationClip { name = "Coin_Pulse" };
        var popCurve = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.08f, 1.22f),
            new Keyframe(0.22f, 1f));
        pulseClip.SetCurve("", typeof(Transform), "localScale.x", popCurve);
        pulseClip.SetCurve("", typeof(Transform), "localScale.y", popCurve);
        pulseClip.SetCurve("", typeof(Transform), "localScale.z", AnimationCurve.Constant(0f, 0.22f, 1f));
        AssetDatabase.AddObjectToAsset(pulseClip, ctrl);

        var sm = ctrl.layers[0].stateMachine;
        var stIdle = sm.AddState("Idle");
        stIdle.motion = idleClip;
        var stPulse = sm.AddState("Pulse");
        stPulse.motion = pulseClip;
        sm.defaultState = stIdle;

        var anyToPulse = sm.AddAnyStateTransition(stPulse);
        anyToPulse.AddCondition(AnimatorConditionMode.If, 0, "Pulse");
        anyToPulse.hasExitTime = false;
        anyToPulse.duration = 0.01f;

        var pulseToIdle = stPulse.AddTransition(stIdle);
        pulseToIdle.hasExitTime = true;
        pulseToIdle.exitTime = 1f;
        pulseToIdle.duration = 0.04f;

        return ctrl;
    }

    static void SetupPoolManager()
    {
        // 1. PopText world-space TextMeshPro prefab
        var popPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PopPrefabPath);
        if (popPrefab == null)
        {
            var popGo = new GameObject("PopText");
            var tmp = popGo.AddComponent<TextMeshPro>();
            tmp.text = "+10";
            tmp.fontSize = 6f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.9f, 0.3f, 1f);
            tmp.raycastTarget = false;
            var rt = popGo.GetComponent<RectTransform>();
            if (rt != null) rt.sizeDelta = new Vector2(5f, 1.5f);
            popPrefab = PrefabUtility.SaveAsPrefabAsset(popGo, PopPrefabPath);
            Object.DestroyImmediate(popGo);
        }

        // 2. BurstParticle prefab (cloned from scene's existing CoinBurst)
        var burstPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BurstPrefabPath);
        if (burstPrefab == null)
        {
            var fb = Object.FindFirstObjectByType<Feedback>(FindObjectsInactive.Include);
            if (fb != null && fb.burst != null)
            {
                var clone = Object.Instantiate(fb.burst.gameObject);
                clone.name = "BurstParticle";
                burstPrefab = PrefabUtility.SaveAsPrefabAsset(clone, BurstPrefabPath);
                Object.DestroyImmediate(clone);
            }
        }

        // 3. DebrisObstacle prefab (already created by ObstacleSetup)
        var debrisPrefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(DebrisPrefabPath);

        // 4. PoolManager singleton in scene
        var pm = Object.FindFirstObjectByType<PoolManager>(FindObjectsInactive.Include);
        if (pm == null)
        {
            var go = new GameObject("PoolManager", typeof(PoolManager));
            pm = go.GetComponent<PoolManager>();
            PrefabUtility.SaveAsPrefabAssetAndConnect(go, PoolPrefabPath, InteractionMode.UserAction);
            pm = go.GetComponent<PoolManager>();
        }

        Undo.RecordObject(pm, "Wire PoolManager Prefabs");
        pm.popTextPrefab = popPrefab != null ? popPrefab.GetComponent<TextMeshPro>() : null;
        pm.burstPrefab = burstPrefab != null ? burstPrefab.GetComponent<ParticleSystem>() : null;
        pm.debrisPrefab = debrisPrefabAsset != null ? debrisPrefabAsset.GetComponent<DebrisObstacle>() : null;
        EditorUtility.SetDirty(pm);
    }

    static AnimationCurve EaseCurve(float t0, float v0, float t1, float v1)
    {
        return AnimationCurve.EaseInOut(t0, v0, t1, v1);
    }

    static void EnsureFolder(string parent, string folderName)
    {
        string full = Path.Combine(parent, folderName).Replace("\\", "/");
        if (!AssetDatabase.IsValidFolder(full))
            AssetDatabase.CreateFolder(parent, folderName);
    }
}
