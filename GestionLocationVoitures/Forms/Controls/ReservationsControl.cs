using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GestionLocationVoitures.Models;
using GestionLocationVoitures.Services;
using GestionLocationVoitures.Utils;

namespace GestionLocationVoitures.Forms.Controls
{
    public class ReservationsControl : UserControl
    {
        private readonly ReservationService _reservationService = new();
        private readonly ClientService _clientService = new();
        private readonly VehiculeService _vehiculeService = new();
        private readonly Action _onDataChanged;
        private readonly Action<int>? _onCreateContractFromReservation;
        private int? _selectedReservationId;

        private ComboBox cmbClients = null!;
        private ComboBox cmbVehicules = null!;
        private DateTimePicker dtpDebut = null!;
        private DateTimePicker dtpFin = null!;
        private Label lblEstimation = null!;
        private Button btnCreer = null!;
        private Button btnConfirmer = null!;
        private Button btnAnnuler = null!;
        private Button btnSupprimer = null!;
        private Button btnSignerContrat = null!;
        private TextBox txtSearch = null!;
        private ComboBox cmbFilterStatut = null!;
        private DataGridView dgvReservations = null!;

        private sealed class ComboItem
        {
            public int Id { get; init; }
            public string Label { get; init; } = "";
            public decimal PrixJour { get; init; }
            public override string ToString() => Label;
        }

        public ReservationsControl(Action onDataChanged, Action<int>? onCreateContractFromReservation = null)
        {
            _onDataChanged = onDataChanged;
            _onCreateContractFromReservation = onCreateContractFromReservation;
            Dock = DockStyle.Fill;
            BackColor = UiTheme.MainBg;
            Padding = new Padding(16);
            InitializeUi();
            ReloadCombos();
            LoadData();
        }

        private void InitializeUi()
        {
            bool isAgent = UserSession.IsAgent;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 165));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var formCard = UiTheme.CreateCardPanel();
            formCard.Dock = DockStyle.Fill;
            formCard.Margin = new Padding(0, 0, 0, 12);

            var lblClient = new Label { Text = "Client :", Font = UiTheme.BoldFont, ForeColor = UiTheme.TextSecondary, Location = new Point(16, 14), AutoSize = true };
            cmbClients = new ComboBox { Location = new Point(16, 36), Width = 240, DropDownStyle = ComboBoxStyle.DropDownList, Font = UiTheme.RegularFont };

            var lblVeh = new Label { Text = "Véhicule :", Font = UiTheme.BoldFont, ForeColor = UiTheme.TextSecondary, Location = new Point(275, 14), AutoSize = true };
            cmbVehicules = new ComboBox { Location = new Point(275, 36), Width = 280, DropDownStyle = ComboBoxStyle.DropDownList, Font = UiTheme.RegularFont };
            cmbVehicules.SelectedIndexChanged += (s, e) => UpdateEstimation();

            var lblDeb = new Label { Text = "Date Début :", Font = UiTheme.BoldFont, ForeColor = UiTheme.TextSecondary, Location = new Point(575, 14), AutoSize = true };
            dtpDebut = new DateTimePicker { Location = new Point(575, 36), Width = 145, Format = DateTimePickerFormat.Short, Font = UiTheme.RegularFont };
            dtpDebut.ValueChanged += (s, e) => UpdateEstimation();

            var lblFin = new Label { Text = "Date Fin :", Font = UiTheme.BoldFont, ForeColor = UiTheme.TextSecondary, Location = new Point(735, 14), AutoSize = true };
            dtpFin = new DateTimePicker { Location = new Point(735, 36), Width = 145, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(2), Font = UiTheme.RegularFont };
            dtpFin.ValueChanged += (s, e) => UpdateEstimation();

            lblEstimation = new Label
            {
                Text = "Estimation : 0,00 DT",
                Font = UiTheme.BoldFont,
                ForeColor = UiTheme.PrimaryBlue,
                Location = new Point(16, 70),
                AutoSize = true
            };

            btnCreer = UiTheme.CreateActionButton(isAgent ? "Créer Réservation" : "Envoyer Demande", UiTheme.SuccessGreen, 165);
            btnConfirmer = UiTheme.CreateActionButton("Confirmer", UiTheme.PrimaryBlue, 115);
            btnAnnuler = UiTheme.CreateActionButton("Annuler", UiTheme.WarningAmber, 115);
            btnSupprimer = UiTheme.CreateActionButton("Supprimer", UiTheme.DangerRed, 115);
            btnSignerContrat = UiTheme.CreateActionButton("Signer Contrat →", Color.FromArgb(124, 58, 237), 155);
            var btnVider = UiTheme.CreateActionButton("Nouvelle / Vider", UiTheme.NeutralSlate, 135);

            int btnY = 100;
            btnCreer.Location = new Point(16, btnY);
            btnCreer.Click += BtnCreer_Click;
            formCard.Controls.Add(btnCreer);

            if (isAgent)
            {
                btnConfirmer.Location = new Point(190, btnY);
                btnAnnuler.Location = new Point(314, btnY);
                btnSupprimer.Location = new Point(438, btnY);
                btnSignerContrat.Location = new Point(562, btnY);
                btnVider.Location = new Point(726, btnY);

                btnConfirmer.Click += BtnConfirmer_Click;
                btnAnnuler.Click += BtnAnnuler_Click;
                btnSupprimer.Click += BtnSupprimer_Click;
                btnSignerContrat.Click += (s, e) =>
                {
                    if (_selectedReservationId.HasValue)
                        _onCreateContractFromReservation?.Invoke(_selectedReservationId.Value);
                };
                btnVider.Click += (s, e) => ResetSelection();

                formCard.Controls.AddRange(new Control[] { btnConfirmer, btnAnnuler, btnSupprimer, btnSignerContrat, btnVider });
            }
            else
            {
                btnAnnuler.Location = new Point(190, btnY);
                btnVider.Location = new Point(314, btnY);
                btnAnnuler.Click += BtnAnnuler_Click;
                btnVider.Click += (s, e) => ResetSelection();
                formCard.Controls.AddRange(new Control[] { btnAnnuler, btnVider });
            }

            formCard.Controls.AddRange(new Control[] { lblClient, cmbClients, lblVeh, cmbVehicules, lblDeb, dtpDebut, lblFin, dtpFin, lblEstimation });

            // Liste
            var listCard = UiTheme.CreateCardPanel();
            listCard.Dock = DockStyle.Fill;

            var topBar = new Panel { Dock = DockStyle.Top, Height = 42 };
            var lblSearch = new Label { Text = "Rechercher :", Font = UiTheme.BoldFont, ForeColor = UiTheme.TextPrimary, Location = new Point(0, 9), AutoSize = true };
            txtSearch = new TextBox { Location = new Point(95, 6), Width = 250, Font = UiTheme.RegularFont };
            txtSearch.TextChanged += (s, e) => LoadData();

            var lblFilter = new Label { Text = "Statut :", Font = UiTheme.BoldFont, ForeColor = UiTheme.TextPrimary, Location = new Point(365, 9), AutoSize = true };
            cmbFilterStatut = new ComboBox { Location = new Point(425, 6), Width = 155, DropDownStyle = ComboBoxStyle.DropDownList, Font = UiTheme.RegularFont };
            cmbFilterStatut.Items.Add("Tous");
            foreach (var st in Enum.GetValues(typeof(StatutReservation)))
                cmbFilterStatut.Items.Add(st!);
            cmbFilterStatut.SelectedIndex = 0;
            cmbFilterStatut.SelectedIndexChanged += (s, e) => LoadData();

            topBar.Controls.AddRange(new Control[] { lblSearch, txtSearch, lblFilter, cmbFilterStatut });

            dgvReservations = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(dgvReservations);
            dgvReservations.CellClick += DgvReservations_CellClick;

            listCard.Controls.Add(dgvReservations);
            listCard.Controls.Add(topBar);

            layout.Controls.Add(formCard, 0, 0);
            layout.Controls.Add(listCard, 0, 1);
            Controls.Add(layout);

            UpdateButtonsState();
        }

        public void ReloadCombos(int? preselectVehiculeId = null)
        {
            if (UserSession.IsClient && UserSession.CurrentClient != null)
            {
                var c = UserSession.CurrentClient;
                cmbClients.DataSource = new List<ComboItem>
                {
                    new ComboItem { Id = c.Id, Label = $"{c.Prenom} {c.Nom} ({c.NumeroPermis})" }
                };
                cmbClients.Enabled = false;
            }
            else
            {
                cmbClients.DataSource = _clientService.GetAllClients()
                    .Select(c => new ComboItem { Id = c.Id, Label = $"{c.Prenom} {c.Nom} ({c.NumeroPermis})" })
                    .ToList();
                cmbClients.Enabled = !_selectedReservationId.HasValue;
            }

            var vehItems = _vehiculeService.GetVehicules()
                .Where(v => v.Statut != StatutVehicule.EnMaintenance)
                .Select(v => new ComboItem
                {
                    Id = v.Id,
                    Label = $"{v.Marque} {v.Modele} [{v.Immatriculation}] - {v.PrixParJour:N0} DT/j",
                    PrixJour = v.PrixParJour
                })
                .ToList();

            cmbVehicules.DataSource = vehItems;
            if (preselectVehiculeId.HasValue)
            {
                var match = vehItems.FirstOrDefault(x => x.Id == preselectVehiculeId.Value);
                if (match != null) cmbVehicules.SelectedItem = match;
            }
            UpdateEstimation();
        }

        private void UpdateEstimation()
        {
            if (cmbVehicules.SelectedItem is not ComboItem veh)
            {
                lblEstimation.Text = "Estimation : —";
                return;
            }
            int jours = (dtpFin.Value.Date - dtpDebut.Value.Date).Days;
            if (jours <= 0) jours = 1;
            decimal total = jours * veh.PrixJour;
            lblEstimation.Text = $"Durée : {jours} jour(s)  •  Montant total estimé : {total:N2} DT";
        }

        public void LoadData()
        {
            int? clientFilter = UserSession.IsClient ? UserSession.CurrentClient?.Id : null;
            StatutReservation? statutFilter = (cmbFilterStatut != null && cmbFilterStatut.SelectedIndex > 0 && cmbFilterStatut.SelectedItem is StatutReservation st)
                ? st : null;

            var list = _reservationService.GetReservations(clientFilter, statutFilter, txtSearch?.Text);
            dgvReservations.DataSource = list.Select(r =>
            {
                int duree = r.CalculerDureeJours();
                return new
                {
                    r.Id,
                    Client = $"{r.Client.Prenom} {r.Client.Nom}",
                    Vehicule = $"{r.Vehicule.Marque} {r.Vehicule.Modele} ({r.Vehicule.Immatriculation})",
                    DateDebut = r.DateDebut.ToString("dd/MM/yyyy"),
                    DateFin = r.DateFin.ToString("dd/MM/yyyy"),
                    Duree = $"{duree} j",
                    Montant = $"{duree * r.Vehicule.PrixParJour:N2} DT",
                    Statut = r.Statut.ToString()
                };
            }).ToList();
        }

        private void DgvReservations_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            _selectedReservationId = Convert.ToInt32(dgvReservations.Rows[e.RowIndex].Cells["Id"].Value);
            UpdateButtonsState();
        }

        private void BtnCreer_Click(object? sender, EventArgs e)
        {
            if (cmbClients.SelectedItem is not ComboItem client || cmbVehicules.SelectedItem is not ComboItem veh)
            {
                MessageBox.Show("Veuillez sélectionner un client et un véhicule.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                _reservationService.CreateReservation(client.Id, veh.Id, dtpDebut.Value, dtpFin.Value);
                ResetSelection();
                ReloadCombos();
                LoadData();
                _onDataChanged();
                MessageBox.Show("Réservation enregistrée avec succès.", "Succès", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Réservation impossible", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnConfirmer_Click(object? sender, EventArgs e)
        {
            if (!_selectedReservationId.HasValue) return;
            try
            {
                _reservationService.ConfirmerReservation(_selectedReservationId.Value);
                ResetSelection();
                ReloadCombos();
                LoadData();
                _onDataChanged();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Confirmation impossible", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnAnnuler_Click(object? sender, EventArgs e)
        {
            if (!_selectedReservationId.HasValue) return;
            try
            {
                int? restrictClient = UserSession.IsClient ? UserSession.CurrentClient?.Id : null;
                _reservationService.AnnulerReservation(_selectedReservationId.Value, restrictClient);
                ResetSelection();
                ReloadCombos();
                LoadData();
                _onDataChanged();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Annulation impossible", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnSupprimer_Click(object? sender, EventArgs e)
        {
            if (!_selectedReservationId.HasValue) return;
            if (MessageBox.Show("Supprimer définitivement cette réservation ?", "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                _reservationService.DeleteReservation(_selectedReservationId.Value);
                ResetSelection();
                ReloadCombos();
                LoadData();
                _onDataChanged();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Suppression impossible", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ResetSelection()
        {
            _selectedReservationId = null;
            dgvReservations.ClearSelection();
            UpdateButtonsState();
        }

        private void UpdateButtonsState()
        {
            bool hasSel = _selectedReservationId.HasValue;
            btnCreer.Enabled = !hasSel;
            if (UserSession.IsAgent)
            {
                cmbClients.Enabled = !hasSel;
                btnConfirmer.Enabled = hasSel;
                btnAnnuler.Enabled = hasSel;
                btnSupprimer.Enabled = hasSel;
                btnSignerContrat.Enabled = hasSel;
            }
            else
            {
                btnAnnuler.Enabled = hasSel;
            }
            cmbVehicules.Enabled = !hasSel;
            dtpDebut.Enabled = !hasSel;
            dtpFin.Enabled = !hasSel;
        }
    }
}