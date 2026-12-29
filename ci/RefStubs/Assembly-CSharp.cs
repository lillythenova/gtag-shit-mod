// Pure signature-only reference stub for headless CI compilation.
// Contains no game implementation code.
using System.Collections.Generic;
using UnityEngine;

namespace GorillaLocomotion.Climbing
{
    public class GorillaVelocityTracker : MonoBehaviour
    {
        public Vector3 GetAverageVelocity(bool worldSpace = false, float maxTimeFromPast = 0.15f, bool doMagnitudeCheck = false) => default;
    }
}

namespace GorillaLocomotion
{
    public class GTPlayer : MonoBehaviour
    {
        public static GTPlayer Instance { get; private set; }
        public Vector3 InstantaneousVelocity => default;
        public LayerMask locomotionEnabledLayers;
        public SphereCollider headCollider;
        public CapsuleCollider bodyCollider;

        public Transform GetControllerTransform(bool isLeftHand) => default;
        public Transform GetHandFollower(bool isLeftHand) => default;
        public Climbing.GorillaVelocityTracker GetHandVelocityTracker(bool isLeftHand) => default;
    }
}

public class ControllerInputPoller : MonoBehaviour
{
    public static ControllerInputPoller instance;
    public float leftControllerIndexFloat;
    public float leftControllerGripFloat;
    public float rightControllerIndexFloat;
    public float rightControllerGripFloat;
    public bool leftControllerIsValid;
    public bool rightControllerIsValid;
    public bool leftControllerPrimaryButton;
    public bool leftControllerSecondaryButton;
    public bool rightControllerPrimaryButton;
    public bool rightControllerSecondaryButton;
    public bool leftControllerTriggerButton;
    public bool rightControllerTriggerButton;
    public Vector2 leftControllerPrimary2DAxis;
}

public class NetPlayer
{
    public int ActorNumber => default;
}

public class NetworkSystem : MonoBehaviour
{
    public static NetworkSystem Instance;
    public bool InRoom => default;
    public string RoomName => default;
    public NetPlayer LocalPlayer => default;
}

public class VRMap
{
    public Transform rigTarget;
}

public class VRRig : MonoBehaviour
{
    public NetPlayer Creator => default;
    public float scaleFactor => default;
    public SkinnedMeshRenderer mainSkin;
    public bool isMyPlayer;
    public bool isOfflineVRRig;
    public VRMap head;
    public Transform headConstraint;
    public VRMap leftHand;
    public VRMap rightHand;
    public Transform leftHandTransform;
    public Transform rightHandTransform;
    public Transform bodyTransform;
    public Color playerColor;

    public Vector3 GetMouthPosition() => default;
}

public class VRRigCache : MonoBehaviour
{
    public static IReadOnlyList<VRRig> ActiveRigs => default;
}

public class GorillaTagger : MonoBehaviour
{
    public static GorillaTagger Instance { get; private set; }
    public VRRig offlineVRRig;
    public SphereCollider headCollider;
    public CapsuleCollider bodyCollider;
    public Transform leftHandTransform;
    public Transform rightHandTransform;

    public void StartVibration(bool forLeftController, float amplitude, float duration) { }
}

public class SnowballThrowable : MonoBehaviour
{
    public bool isLeftHanded;
    public void SetSnowballActiveLocal(bool enabled) { }
}

public class SnowballMaker : MonoBehaviour
{
    public static SnowballMaker leftHandInstance { get; private set; }
    public static SnowballMaker rightHandInstance { get; private set; }
    public SnowballThrowable[] snowballs => default;
    public bool isLeftHand;
}

public class SnowballGrabZone : MonoBehaviour
{
    public int materialIndex;
    public bool CanLocalPlayerGrab => default;
}

public class GorillaGameManager : MonoBehaviour
{
    public static GorillaGameManager instance;
}

public class GorillaPaintbrawlManager : GorillaGameManager
{
    public bool OnBlueTeam(NetPlayer player) => default;
    public bool OnRedTeam(NetPlayer player) => default;
}

public class PaintbrawlBalloons : MonoBehaviour
{
    public Color orangeColor;
    public Color blueColor;
    public Color defaultColor;
}

public class Slingshot : MonoBehaviour
{
    protected virtual void LateUpdateShared() { }
}

public class SlingshotProjectile : MonoBehaviour
{
    public NetPlayer projectileOwner;
    public GameObject surfaceImpactEffectPrefab;
    public GameObject playerImpactEffectPrefab;
    public Color defaultColor;
    public Color orangeColor;
    public Color blueColor;
    public Renderer defaultBall;
    public Renderer orangeBall;
    public Renderer blueBall;
    public bool IsLaunched => default;

    public void ApplyTeamModelAndColor(bool blueTeam, bool orangeTeam, bool shouldOverrideColor, Color overrideColor) { }
    public void Deactivate() { }
}
