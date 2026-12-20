using System;
using MelonLoader;
using UnityEngine;
using UnityEngine.SubsystemsImplementation;
using UnityEngine.XR;

[assembly: MelonInfo(typeof(OpenXRCreateOnlyProbe.CreateOnlyProbe), "OpenXR Create-Only Probe", "1.0.0", "Codex")]
[assembly: MelonGame("Endnight", "SonsOfTheForest")]

namespace OpenXRCreateOnlyProbe
{
    public sealed class CreateOnlyProbe : MelonMod
    {
        private bool _attempted;

        public override void OnUpdate()
        {
            if (_attempted)
            {
                return;
            }

            _attempted = true;
            MelonLogger.Msg("[CREATE-ONLY] BEGIN");

            XRDisplaySubsystemDescriptor openXrDisplay = null;
            var descriptors = SubsystemDescriptorStore.s_IntegratedDescriptors;
            for (int index = 0; index < descriptors.Count; index++)
            {
                XRDisplaySubsystemDescriptor descriptor = descriptors[index].TryCast<XRDisplaySubsystemDescriptor>();
                if (descriptor != null && descriptor.id == "OpenXR Display")
                {
                    openXrDisplay = descriptor;
                    break;
                }
            }

            if (openXrDisplay == null)
            {
                MelonLogger.Error("[CREATE-ONLY] DESCRIPTOR_NOT_FOUND id=OpenXR Display");
                return;
            }

            MelonLogger.Msg("[CREATE-ONLY] DESCRIPTOR_FOUND id=OpenXR Display");

            try
            {
                XRDisplaySubsystem subsystem = openXrDisplay.Create();
                if (subsystem == null)
                {
                    MelonLogger.Msg("[CREATE-ONLY] RESULT=NULL");
                }
                else
                {
                    MelonLogger.Msg("[CREATE-ONLY] RESULT=VALID");
                }
            }
            catch (Exception exception)
            {
                MelonLogger.Error($"[CREATE-ONLY] RESULT=EXCEPTION exception={exception}");
            }
        }
    }
}
