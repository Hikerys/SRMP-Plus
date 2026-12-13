namespace SRMultiplayer.Networking
{
    public class NetworkDroneAmmo : DroneAmmo
    {
        public Drone Drone;

        public NetworkDroneAmmo(Drone drone) : base()
        {
            Drone = drone;
        }
    }
}
