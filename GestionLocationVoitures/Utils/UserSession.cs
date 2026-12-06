using GestionLocationVoitures.Models;

namespace GestionLocationVoitures.Utils
{
    public static class UserSession
    {
        public static Agent? CurrentAgent { get; private set; }
        public static Client? CurrentClient { get; private set; }

        public static bool IsAgent => CurrentAgent != null;
        public static bool IsClient => CurrentClient != null;
        public static bool IsAuthenticated => IsAgent || IsClient;

        public static string DisplayName =>
            CurrentAgent != null ? $"{CurrentAgent.Prenom} {CurrentAgent.Nom}" :
            CurrentClient != null ? $"{CurrentClient.Prenom} {CurrentClient.Nom}" :
            "Invité";

        public static string RoleLabel =>
            CurrentAgent != null ? $"Agent • {CurrentAgent.Poste}" :
            CurrentClient != null ? $"Client • Permis {CurrentClient.NumeroPermis}" :
            "Non connecté";

        public static void LoginAsAgent(Agent agent)
        {
            CurrentAgent = agent;
            CurrentClient = null;
        }

        public static void LoginAsClient(Client client)
        {
            CurrentClient = client;
            CurrentAgent = null;
        }

        public static void Logout()
        {
            CurrentAgent = null;
            CurrentClient = null;
        }
    }
}
