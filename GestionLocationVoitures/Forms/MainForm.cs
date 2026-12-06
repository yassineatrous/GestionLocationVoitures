using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using GestionLocationVoitures.Forms.Controls;
using GestionLocationVoitures.Services;
using GestionLocationVoitures.Utils;

namespace GestionLocationVoitures.Forms
{
    public class MainForm : Form
    {
        private readonly DashboardService _dashboardService = new();
        private readonly List<Button> _navButtons = new();

        private Panel sidebarPanel = null!;
        private Panel contentHost = null!;
        private Label lblPageTitle = null!;
        private Label lblPageSubtitle = null!;
        private Label lblStatusKpi = null!;

        private DashboardControl? _dashboardCtrl;
        private ClientsControl? _clientsCtrl;
        private VehiculesControl? _vehiculesCtrl;
        private ReservationsControl? _reservationsCtrl;
        private ContratsControl? _contratsCtrl;
        private EntretiensControl? _entretiensCtrl;

        public bool SwitchProfileRequested { get; private set; }

        public MainForm()
        {
            Text = "Gestion de Location de Voitures — .NET 10";
            Size = new Size(1260, 780);
            MinimumSize = new Size(1100, 680);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = UiTheme.MainBg;

            InitializeShell();
            BuildRoleNavigation();
            RefreshGlobalKpis();
        }

        private void InitializeShell()
        {
            // Barre latérale gauche (Sidebar moderne)
            sidebarPanel = new Panel
            {
                Dock = DockStyle.Left,
                Width = 235,
                BackColor = UiTheme.SidebarBg
            };

            var brandBox = new Panel
            {
                Dock = DockStyle.Top,
                Height = 76,
                BackColor = Color.FromArgb(10, 16, 30),
                Padding = new Padding(16, 14, 16, 10)
            };

            var lblBrand = new Label
            {
                Text = "AUTO-LOC PRO",
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(16, 14),
                AutoSize = true
            };

            var lblVersion = new Label
            {
                Text = "Gestion de Location • v2.0",
                Font = UiTheme.SmallFont,
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(16, 42),
                AutoSize = true
            };
            brandBox.Controls.AddRange(new Control[] { lblBrand, lblVersion });

            // Carte profil connecté en bas de sidebar
            var profileFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 112,
                BackColor = Color.FromArgb(10, 16, 30),
                Padding = new Padding(14)
            };

            var lblUser = new Label
            {
                Text = UserSession.DisplayName,
                Font = UiTheme.BoldFont,
                ForeColor = Color.White,
                Location = new Point(14, 12),
                AutoSize = true
            };

            var lblRole = new Label
            {
                Text = UserSession.RoleLabel,
                Font = UiTheme.SmallFont,
                ForeColor = UserSession.IsAgent ? Color.FromArgb(96, 165, 250) : Color.FromArgb(74, 222, 128),
                Location = new Point(14, 34),
                AutoSize = true
            };

            var btnSwitchProfile = UiTheme.CreateActionButton("Changer de profil", UiTheme.SidebarHover, 205);
            btnSwitchProfile.Height = 32;
            btnSwitchProfile.Location = new Point(14, 64);
            btnSwitchProfile.Click += (s, e) =>
            {
                SwitchProfileRequested = true;
                Close();
            };

            profileFooter.Controls.AddRange(new Control[] { lblUser, lblRole, btnSwitchProfile });

            sidebarPanel.Controls.Add(profileFooter);
            sidebarPanel.Controls.Add(brandBox);

            // En-tête de page en haut
            var topHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 68,
                BackColor = Color.White
            };
            topHeader.Paint += (s, e) =>
            {
                using var pen = new Pen(UiTheme.BorderColor, 1);
                e.Graphics.DrawLine(pen, 0, topHeader.Height - 1, topHeader.Width, topHeader.Height - 1);
            };

            lblPageTitle = new Label
            {
                Text = "Tableau de Bord",
                Font = UiTheme.TitleFont,
                ForeColor = UiTheme.TextPrimary,
                Location = new Point(20, 10),
                AutoSize = true
            };

            lblPageSubtitle = new Label
            {
                Text = "Vue d'ensemble en temps réel",
                Font = UiTheme.SmallFont,
                ForeColor = UiTheme.TextSecondary,
                Location = new Point(22, 40),
                AutoSize = true
            };

            topHeader.Controls.AddRange(new Control[] { lblPageTitle, lblPageSubtitle });

            // Barre d'état KPI en bas
            var statusStrip = new StatusStrip
            {
                BackColor = Color.White,
                SizingGrip = false
            };
            lblStatusKpi = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = UiTheme.SmallFont,
                ForeColor = UiTheme.TextSecondary,
                Padding = new Padding(16, 0, 0, 0)
            };
            var bottomBar = new Panel { Dock = DockStyle.Bottom, Height = 30, BackColor = Color.White };
            bottomBar.Paint += (s, e) =>
            {
                using var pen = new Pen(UiTheme.BorderColor, 1);
                e.Graphics.DrawLine(pen, 0, 0, bottomBar.Width, 0);
            };
            bottomBar.Controls.Add(lblStatusKpi);

            // Zone centrale dynamique
            contentHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.MainBg
            };

            Controls.Add(contentHost);
            Controls.Add(topHeader);
            Controls.Add(bottomBar);
            Controls.Add(sidebarPanel);
        }

        private void BuildRoleNavigation()
        {
            int y = 92;

            if (UserSession.IsAgent)
            {
                _dashboardCtrl = new DashboardControl();
                _clientsCtrl = new ClientsControl(OnAnyDataChanged);
                _vehiculesCtrl = new VehiculesControl(OnAnyDataChanged);
                _reservationsCtrl = new ReservationsControl(OnAnyDataChanged, OpenContractFromReservation);
                _contratsCtrl = new ContratsControl(OnAnyDataChanged);
                _entretiensCtrl = new EntretiensControl(OnAnyDataChanged);

                AddNavButton("Tableau de Bord", "Indicateurs KPI, chiffre d'affaires et activité récente", _dashboardCtrl, ref y, true);
                AddNavButton("Clients", "Gestion du fichier clients et numéros de permis", _clientsCtrl, ref y);
                AddNavButton("Véhicules", "Gestion du parc automobile, tarifs et disponibilités", _vehiculesCtrl, ref y);
                AddNavButton("Réservations", "Planification, confirmation et détection des conflits", _reservationsCtrl, ref y);
                AddNavButton("Contrats de Location", "Signature de contrats, retours véhicules et impression HTML", _contratsCtrl, ref y);
                AddNavButton("Entretiens", "Maintenance préventive, réparations et immobilisation", _entretiensCtrl, ref y);
            }
            else
            {
                _vehiculesCtrl = new VehiculesControl(OnAnyDataChanged, StartBookingForVehicle);
                _reservationsCtrl = new ReservationsControl(OnAnyDataChanged);
                _contratsCtrl = new ContratsControl(OnAnyDataChanged);

                AddNavButton("Catalogue Véhicules", "Parcourez les véhicules disponibles à la location", _vehiculesCtrl, ref y, true);
                AddNavButton("Mes Réservations", "Suivez ou annulez vos demandes de réservation", _reservationsCtrl, ref y);
                AddNavButton("Mes Contrats", "Consultez et imprimez vos contrats de location", _contratsCtrl, ref y);
            }
        }

        private void AddNavButton(string title, string subtitle, UserControl view, ref int y, bool selectInitial = false)
        {
            var btn = new Button
            {
                Text = $"   {title}",
                TextAlign = ContentAlignment.MiddleLeft,
                Font = UiTheme.BoldFont,
                ForeColor = Color.FromArgb(203, 213, 225),
                BackColor = UiTheme.SidebarBg,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(12, y),
                Size = new Size(211, 42),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = UiTheme.SidebarHover;

            btn.Click += (s, e) => ActivateView(btn, title, subtitle, view);

            sidebarPanel.Controls.Add(btn);
            _navButtons.Add(btn);
            y += 48;

            if (selectInitial)
            {
                ActivateView(btn, title, subtitle, view);
            }
        }

        private void ActivateView(Button activeBtn, string title, string subtitle, UserControl view)
        {
            foreach (var b in _navButtons)
            {
                b.BackColor = UiTheme.SidebarBg;
                b.ForeColor = Color.FromArgb(203, 213, 225);
            }
            activeBtn.BackColor = UiTheme.SidebarActive;
            activeBtn.ForeColor = Color.White;

            lblPageTitle.Text = title;
            lblPageSubtitle.Text = subtitle;

            if (view is DashboardControl d) d.RefreshData();
            if (view is VehiculesControl v) v.LoadData();
            if (view is ReservationsControl r) { r.ReloadCombos(); r.LoadData(); }
            if (view is ContratsControl c) { c.ReloadCombos(); c.LoadData(); }
            if (view is EntretiensControl ent) { ent.ReloadVehicules(); ent.LoadData(); }

            contentHost.Controls.Clear();
            contentHost.Controls.Add(view);
        }

        private void StartBookingForVehicle(int vehiculeId)
        {
            if (_reservationsCtrl == null || _navButtons.Count < 2) return;
            _reservationsCtrl.ReloadCombos(vehiculeId);
            ActivateView(_navButtons[1], "Mes Réservations", "Finalisez votre demande de réservation", _reservationsCtrl);
        }

        private void OpenContractFromReservation(int reservationId)
        {
            if (_contratsCtrl == null || _navButtons.Count < 5) return;
            _contratsCtrl.ReloadCombos(reservationId);
            ActivateView(_navButtons[4], "Contrats de Location", "Signature du contrat pour la réservation sélectionnée", _contratsCtrl);
        }

        private void OnAnyDataChanged()
        {
            _dashboardCtrl?.RefreshData();
            _vehiculesCtrl?.LoadData();
            _reservationsCtrl?.ReloadCombos();
            _reservationsCtrl?.LoadData();
            _contratsCtrl?.ReloadCombos();
            _contratsCtrl?.LoadData();
            _entretiensCtrl?.ReloadVehicules();
            _entretiensCtrl?.LoadData();
            RefreshGlobalKpis();
        }

        private void RefreshGlobalKpis()
        {
            var s = _dashboardService.GetStats();
            lblStatusKpi.Text =
                $"Clients : {s.TotalClients}   |   Parc : {s.VehiculesDisponibles} dispo / {s.TotalVehicules} total   |   " +
                $"Réservations confirmées : {s.ReservationsConfirmees}   |   Contrats en cours : {s.ContratsEnCours}   |   " +
                $"CA Contrats : {s.ChiffreAffairesContrats:N2} DT";
        }
    }
}