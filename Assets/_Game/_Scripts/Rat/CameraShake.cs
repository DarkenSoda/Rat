using Unity.Cinemachine;
using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Adds <see cref="RatCameraRig.Shake"/> (the landing jolt) to the rat camera after Cinemachine has placed and damped
    /// it, so the jolt is not smoothed away. The rig adds this to its camera when the game starts.
    /// </summary>
    [AddComponentMenu("")]
    public class CameraShake : CinemachineExtension
    {
        public RatCameraRig rig;

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage,
            ref CameraState state, float deltaTime)
        {
            if (stage == CinemachineCore.Stage.Noise && rig != null) state.PositionCorrection += rig.Shake;
        }
    }
}
