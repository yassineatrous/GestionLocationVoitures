using System;
using System.Drawing;
using System.Windows.Forms;
using GestionLocationVoitures.Services;
using GestionLocationVoitures.Utils;

namespace GestionLocationVoitures.Forms
{
    public class LoginForm : Form
    {
        private readonly ClientService _clientService = new();

        private TextBox txtAgentId = null!;
        private TextBox txtAgentPwd = null!;
        private TextBox txtClientId = null!;
        private TextBox txtClientPwd = null!;

        private TextBox txtNewNom = null!;
        private TextBox txtNewPrenom = null!;
        private TextBox txtNewTel = null!;
        private TextBox txtNewEmail = null!;
        private TextBox txtNewPermis = null!;
        private TextBox txtNewPwd = null!;

        public LoginForm()
        {
            Text = "Connexion Sécurisée — Gestion de Location de Voitures";
            Size = new Size(860, 590);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            BackColor = UiTheme.MainBg;

            InitializeUi();
        }

        private void InitializeUi()
        {
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 82,
                BackColor = UiTheme.SidebarBg
            };

            var lblTitle = new Label
            {
                Text = "GESTION DE LOCATION DE VOITURES",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(26, 16),
                AutoSize = true
            };

            var lblSub = new Label
            {
                Text = "Authentification requise — Espace Agent d'agence ou Portail Client",
                Font = UiTheme.RegularFont,
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(28, 48),
                AutoSize = true
            };

            header.Controls.AddRange(new Control[] { lblTitle, lblSub });

            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(20)
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));

            // --- CARTE AGENT ---
            var agentCard = UiTheme.CreateCardPanel();
            agentCard.Dock = DockStyle.Fill;
            agentCard.Margin = new Padding(0, 0, 10, 0);

            var badgeAgent = new Label
            {
                Text = "BACK-OFFICE AGENCE",
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = UiTheme.PrimaryBlue,
                Location = new Point(18, 18),
                AutoSize = true
            };

            var lblAgentTitle = new Label
            {
                Text = "Connexion Agent",
                Font = UiTheme.TitleFont,
                ForeColor = UiTheme.TextPrimary,
                Location = new Point(16, 38),
                AutoSize = true
            };

            AddField(agentCard, "Matricule ou Email :", out txtAgentId, 18, 84, 320);
            AddField(agentCard, "Mot de passe :", out txtAgentPwd, 18, 138, 320, isPassword: true);

            var btnLoginAgent = UiTheme.CreateActionButton("Se connecter (Agent) →", UiTheme.PrimaryBlue, 320);
            btnLoginAgent.Height = 38;
            btnLoginAgent.Location = new Point(18, 198);
            btnLoginAgent.Click += BtnLoginAgent_Click;

            var lblHintAgent = new Label
            {
                Text = "Démo : AG-001 / admin123   ou   AG-002 / agent123",
                Font = UiTheme.SmallFont,
                ForeColor = UiTheme.TextSecondary,
                Location = new Point(18, 248),
                AutoSize = true
            };

            agentCard.Controls.AddRange(new Control[]
            {
                badgeAgent, lblAgentTitle, btnLoginAgent, lblHintAgent
            });

            // --- CARTE CLIENT ---
            var clientCard = UiTheme.CreateCardPanel();
            clientCard.Dock = DockStyle.Fill;
            clientCard.Margin = new Padding(10, 0, 0, 0);

            var badgeClient = new Label
            {
                Text = "PORTAIL RÉSERVATION",
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = UiTheme.SuccessGreen,
                Location = new Point(18, 18),
                AutoSize = true
            };

            var lblClientTitle = new Label
            {
                Text = "Espace Client",
                Font = UiTheme.TitleFont,
                ForeColor = UiTheme.TextPrimary,
                Location = new Point(16, 38),
                AutoSize = true
            };

            AddField(clientCard, "Email ou N° Permis :", out txtClientId, 18, 74, 175);
            AddField(clientCard, "Mot de passe :", out txtClientPwd, 203, 74, 165, isPassword: true);

            var btnLoginClient = UiTheme.CreateActionButton("Connexion Client →", UiTheme.SuccessGreen, 350);
            btnLoginClient.Height = 34;
            btnLoginClient.Location = new Point(18, 128);
            btnLoginClient.Click += BtnLoginClient_Click;

            var lblHintClient = new Label
            {
                Text = "Démo : TN-884120 / client123",
                Font = UiTheme.SmallFont,
                ForeColor = UiTheme.TextSecondary,
                Location = new Point(18, 166),
                AutoSize = true
            };

            var sep = new Label
            {
                Text = "— Ou créer un compte client —",
                Font = UiTheme.SmallFont,
                ForeColor = UiTheme.TextSecondary,
                Location = new Point(18, 192),
                AutoSize = true
            };

            AddField(clientCard, "Nom :", out txtNewNom, 18, 212, 168);
            AddField(clientCard, "Prénom :", out txtNewPrenom, 200, 212, 168);
            AddField(clientCard, "Téléphone :", out txtNewTel, 18, 260, 168);
            AddField(clientCard, "N° Permis :", out txtNewPermis, 200, 260, 168);
            AddField(clientCard, "Email :", out txtNewEmail, 18, 308, 168);
            AddField(clientCard, "Mot de passe :", out txtNewPwd, 200, 308, 168, isPassword: true);

            var btnRegisterClient = UiTheme.CreateActionButton("Créer mon compte & Entrer", UiTheme.NeutralSlate, 350);
            btnRegisterClient.Height = 34;
            btnRegisterClient.Location = new Point(18, 362);
            btnRegisterClient.Click += BtnRegisterClient_Click;

            clientCard.Controls.AddRange(new Control[]
            {
                badgeClient, lblClientTitle, btnLoginClient, lblHintClient, sep, btnRegisterClient
            });

            grid.Controls.Add(agentCard, 0, 0);
            grid.Controls.Add(clientCard, 1, 0);

            Controls.Add(grid);
            Controls.Add(header);
        }

        private static void AddField(Panel parent, string label, out TextBox box, int x, int y, int width, bool isPassword = false)
        {
            var lbl = new Label { Text = label, Font = UiTheme.SmallFont, ForeColor = UiTheme.TextSecondary, Location = new Point(x, y), AutoSize = true };
            box = new TextBox
            {
                Location = new Point(x, y + 17),
                Width = width,
                Font = UiTheme.RegularFont,
                UseSystemPasswordChar = isPassword
            };
            parent.Controls.Add(lbl);
            parent.Controls.Add(box);
        }

        private void BtnLoginAgent_Click(object? sender, EventArgs e)
        {
            var agent = _clientService.AuthenticateAgent(txtAgentId.Text, txtAgentPwd.Text);
            if (agent == null)
            {
                MessageBox.Show("Identifiant ou mot de passe agent incorrect.", "Échec de connexion", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            UserSession.LoginAsAgent(agent);
            DialogResult = DialogResult.OK;
            Close();
        }

        private void BtnLoginClient_Click(object? sender, EventArgs e)
        {
            var client = _clientService.AuthenticateClient(txtClientId.Text, txtClientPwd.Text);
            if (client == null)
            {
                MessageBox.Show("Email/Permis ou mot de passe client incorrect.", "Échec de connexion", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            UserSession.LoginAsClient(client);
            DialogResult = DialogResult.OK;
            Close();
        }

        private void BtnRegisterClient_Click(object? sender, EventArgs e)
        {
            try
            {
                var client = _clientService.AddClient(
                    txtNewNom.Text, txtNewPrenom.Text, txtNewTel.Text, txtNewEmail.Text, txtNewPermis.Text, txtNewPwd.Text);
                UserSession.LoginAsClient(client);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Inscription Client", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}