using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GestionLocationVoitures.Services;
using GestionLocationVoitures.Utils;

namespace GestionLocationVoitures.Forms.Controls
{
    public class DashboardControl : UserControl
    {
        private readonly DashboardService _dashboardService = new();
        private readonly ReservationService _reservationService = new();
        private readonly ContratService _contratService = new();

        private Label lblCaTotal = null!;
        private Label lblRevenuPrev = null!;
        private Label lblParcInfo = null!;
        private Label lblContratsInfo = null!;
        private Label lblEntretiensCout = null!;
        private ProgressBar pbOccupation = null!;
        private Label lblOccupationPct = null!;
        private DataGridView dgvRecentReservations = null!;
        private DataGridView dgvActiveContrats = null!;

        public DashboardControl()
        {
            Dock = DockStyle.Fill;
            BackColor = UiTheme.MainBg;
            Padding = new Padding(16);
            InitializeUi();
            RefreshData();
        }

        private void InitializeUi()
        {
            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 1
            };
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 115));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            // 1. Cartes KPI supérieures
            var kpiGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 10)
            };
            for (int i = 0; i < 4; i++)
                kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

            kpiGrid.Controls.Add(BuildKpiCard("CHIFFRE D'AFFAIRES (CONTRATS)", out lblCaTotal, UiTheme.SuccessGreen), 0, 0);
            kpiGrid.Controls.Add(BuildKpiCard("REVENU PRÉVISIONNEL (CONFIRMÉES)", out lblRevenuPrev, UiTheme.PrimaryBlue), 1, 0);
            kpiGrid.Controls.Add(BuildKpiCard("ÉTAT DU PARC AUTOMOBILE", out lblParcInfo, UiTheme.WarningAmber), 2, 0);
            kpiGrid.Controls.Add(BuildKpiCard("CONTRATS & ENTRETIENS", out lblContratsInfo, UiTheme.NeutralSlate, out lblEntretiensCout), 3, 0);

            // 2. Barre de taux d'occupation
            var occCard = UiTheme.CreateCardPanel();
            occCard.Dock = DockStyle.Fill;
            occCard.Margin = new Padding(0, 0, 0, 10);

            var lblOccTitle = new Label
            {
                Text = "TAUX D'OCCUPATION DU PARC (VÉHICULES RÉSERVÉS OU LOUÉS)",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = UiTheme.TextSecondary,
                Location = new Point(14, 10),
                AutoSize = true
            };

            lblOccupationPct = new Label
            {
                Text = "0%",
                Font = UiTheme.BoldFont,
                ForeColor = UiTheme.PrimaryBlue,
                Location = new Point(460, 8),
                AutoSize = true
            };

            pbOccupation = new ProgressBar
            {
                Location = new Point(14, 34),
                Height = 22,
                Width = 880,
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
                Maximum = 100
            };

            occCard.Controls.AddRange(new Control[] { lblOccTitle, lblOccupationPct, pbOccupation });

            // 3. Deux grilles d'activité récente
            var tablesGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1
            };
            tablesGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tablesGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            var leftCard = UiTheme.CreateCardPanel();
            leftCard.Dock = DockStyle.Fill;
            leftCard.Margin = new Padding(0, 0, 6, 0);
            var lblLeft = new Label { Text = "Dernières Réservations", Font = UiTheme.SectionFont, ForeColor = UiTheme.TextPrimary, Dock = DockStyle.Top, Height = 28 };
            dgvRecentReservations = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(dgvRecentReservations);
            leftCard.Controls.Add(dgvRecentReservations);
            leftCard.Controls.Add(lblLeft);

            var rightCard = UiTheme.CreateCardPanel();
            rightCard.Dock = DockStyle.Fill;
            rightCard.Margin = new Padding(6, 0, 0, 0);
            var lblRight = new Label { Text = "Contrats de Location Récents", Font = UiTheme.SectionFont, ForeColor = UiTheme.TextPrimary, Dock = DockStyle.Top, Height = 28 };
            dgvActiveContrats = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(dgvActiveContrats);
            rightCard.Controls.Add(dgvActiveContrats);
            rightCard.Controls.Add(lblRight);

            tablesGrid.Controls.Add(leftCard, 0, 0);
            tablesGrid.Controls.Add(rightCard, 1, 0);

            mainLayout.Controls.Add(kpiGrid, 0, 0);
            mainLayout.Controls.Add(occCard, 0, 1);
            mainLayout.Controls.Add(tablesGrid, 0, 2);

            Controls.Add(mainLayout);
        }

        private Panel BuildKpiCard(string title, out Label mainValue, Color accentColor)
        {
            return BuildKpiCard(title, out mainValue, accentColor, out _);
        }

        private Panel BuildKpiCard(string title, out Label mainValue, Color accentColor, out Label subValue)
        {
            var card = UiTheme.CreateCardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(4);

            var accentBar = new Panel
            {
                BackColor = accentColor,
                Dock = DockStyle.Left,
                Width = 5
            };

            var lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = UiTheme.TextSecondary,
                Location = new Point(16, 10),
                AutoSize = true
            };

            mainValue = new Label
            {
                Text = "0",
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = UiTheme.TextPrimary,
                Location = new Point(16, 32),
                AutoSize = true
            };

            subValue = new Label
            {
                Text = "",
                Font = UiTheme.SmallFont,
                ForeColor = UiTheme.TextSecondary,
                Location = new Point(16, 64),
                AutoSize = true
            };

            card.Controls.Add(lblTitle);
            card.Controls.Add(mainValue);
            card.Controls.Add(subValue);
            card.Controls.Add(accentBar);
            return card;
        }

        public void RefreshData()
        {
            var stats = _dashboardService.GetStats();
            lblCaTotal.Text = $"{stats.ChiffreAffairesContrats:N2} DT";
            lblRevenuPrev.Text = $"{stats.RevenuPrevisionnelReservations:N2} DT";
            lblParcInfo.Text = $"{stats.VehiculesDisponibles} Dispo / {stats.TotalVehicules} Total";
            lblContratsInfo.Text = $"{stats.ContratsEnCours} En cours ({stats.ContratsClotures} clos)";
            lblEntretiensCout.Text = $"Coût entretiens : {stats.CoutTotalEntretiens:N2} DT";

            int pct = (int)Math.Round(stats.TauxOccupationPourcent);
            pbOccupation.Value = Math.Clamp(pct, 0, 100);
            lblOccupationPct.Text = $"{stats.TauxOccupationPourcent:F1}% ({stats.VehiculesLoues} loués, {stats.VehiculesReserves} réservés, {stats.VehiculesMaintenance} maintenance)";

            dgvRecentReservations.DataSource = _reservationService.GetReservations()
                .Take(10)
                .Select(r => new
                {
                    ID = r.Id,
                    Client = $"{r.Client.Prenom} {r.Client.Nom}",
                    Vehicule = $"{r.Vehicule.Marque} {r.Vehicule.Modele}",
                    Du = r.DateDebut.ToString("dd/MM/yyyy"),
                    Au = r.DateFin.ToString("dd/MM/yyyy"),
                    Statut = r.Statut.ToString()
                }).ToList();

            dgvActiveContrats.DataSource = _contratService.GetContrats()
                .Take(10)
                .Select(c => new
                {
                    Contrat = $"#{c.Id:D3}",
                    Client = $"{c.Reservation.Client.Prenom} {c.Reservation.Client.Nom}",
                    Vehicule = c.Reservation.Vehicule.Immatriculation,
                    Montant = $"{c.MontantTotal:N2} DT",
                    Statut = c.EstCloture ? "Clôturé" : "En cours"
                }).ToList();
        }
    }
}