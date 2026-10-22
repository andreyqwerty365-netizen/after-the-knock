#if UNITY_EDITOR
using UnityEngine;
namespace AfterTheKnock
{
    // Every scoped editor acceptance starts silent before creating a game view.
    public static class MeshyInteractiveAcceptance
    {
        static void Mute(){AudioListener.volume=0;AudioListener.pause=true;}
        public static void Mechanisms(){Mute();MeshyMechanismSmoke.Run();}
        public static void Medicine(){Mute();MedicineMeshySmoke.Run();}
        public static void Cistern(){Mute();CisternSmoke.Run();}
        public static void Cabinet(){Mute();MedicineCabinetSmoke.Run();}
        public static void Rotation(){Mute();MedicineRotationSmoke.Run();}
    }
}
#endif
