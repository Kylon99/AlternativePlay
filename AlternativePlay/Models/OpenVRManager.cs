using System;
using Valve.VR;

namespace AlternativePlay.Models
{
    public class OpenVRManager
    {
        public CVRSystem System { get; private set; }

        public OpenVRManager()
        {
            var error = EVRInitError.None;
            try
            {
                this.System = OpenVR.Init(ref error, EVRApplicationType.VRApplication_Other);
            }
            catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException)
            {
                AlternativePlay.Logger.Warn($"OpenVR library unavailable: {exception.Message}");
                return;
            }

            if (error != EVRInitError.None)
            {
                AlternativePlay.Logger.Warn($"OpenVR unavailable: {error}");
            }
        }
    }
}
