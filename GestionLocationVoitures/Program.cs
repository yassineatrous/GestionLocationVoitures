using System;
using System.Windows.Forms;
using GestionLocationVoitures.Data;
using GestionLocationVoitures.Forms;
using GestionLocationVoitures.Utils;

namespace GestionLocationVoitures
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            try
            {
                DbInitializer.Initialize();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur d'initialisation de la base de données :\n{ex.Message}",
                    "Erreur Critique", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            while (true)
            {
                using var loginForm = new LoginForm();
                if (loginForm.ShowDialog() != DialogResult.OK || !UserSession.IsAuthenticated)
                {
                    break;
                }

                using var mainForm = new MainForm();
                Application.Run(mainForm);

                if (!mainForm.SwitchProfileRequested)
                {
                    break;
                }

                UserSession.Logout();
            }
        }
    }
}