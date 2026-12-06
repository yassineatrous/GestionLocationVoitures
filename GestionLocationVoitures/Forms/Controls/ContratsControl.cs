using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GestionLocationVoitures.Services;
using GestionLocationVoitures.Utils;

namespace GestionLocationVoitures.Forms.Controls
{
    public class ContratsControl : UserControl
    {
        private readonly ContratService _contratService = new();
        private readonly ClientService _clientService = new();
        private readonly Action _onDataChanged;
        private int? _selectedContratId;
        private int _selectedKmDepart;

        private ComboBox cmbReservations = null!;
        private ComboBox cmbAgents = null!;
        private NumericUpDown numCaution = null!;
        private DateTimePicker dtpRetourEffectif = null!;
        private NumericUpDown numKmRetour = null!;
        private Button btnCreerContrat = null!;
        private Button btnCloturer = null!;
        private Button btnExporterHtml = null!;
        private DataGridView dgvContrats = null!;

        private sealed class ResComboItem
        {
            public int Id { get; init; }
            public string Label { get; init; } = "";
            public override string ToString() => Label;
        }

        private sealed class AgentComboItem
        {
            public int Id { get; init; }
            public string Label { get; init; } = "";
            public override string ToString() => Label;
        }

        public ContratsControl(Action onDataChanged)
        {
            _onDataChanged = onDataChanged;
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
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = isAgent ? 2 : 1, ColumnCount = 1 };

            if (isAgent)
            {
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 185));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

                var formCard = UiTheme.CreateCardPanel();
                formCard.Dock = DockStyle.Fill;
                formCard.Margin = new Padding(0, 0, 0, 12);

                // Ligne 1 : Ouverture de contrat
                var lblRes = new Label { Text = "Réservation confirmée :", Font = UiTheme.BoldFont, ForeColor = UiTheme.TextSecondary, Location = new Point(16, 12), AutoSize = true };
                cmbReservations = new ComboBox { Location = new Point(16, 34), Width = 350, DropDownStyle = ComboBoxStyle.DropDownList, Font = UiTheme.RegularFont };

                var lblAgent = new Label { Text = "Agent signataire :", Font = UiTheme.BoldFont, ForeColor = UiTheme.TextSecondary, Location = new Point(385, 12), AutoSize = true };
                cmbAgents = new ComboBox { Location = new Point(385, 34), Width = 230, DropDownStyle = ComboBoxStyle.DropDownList, Font = UiTheme.RegularFont };

                var lblCaution = new Label { Text = "Caution (DT) :", Font = UiTheme.BoldFont, ForeColor = UiTheme.TextSecondary, Location = new Point(635, 12), AutoSize = true };
                numCaution = new NumericUpDown { Location = new Point(635, 34), Width = 120, Maximum = 50000, Increment = 100, Value = 500, DecimalPlaces = 2, Font = UiTheme.RegularFont };

                btnCreerContrat = UiTheme.CreateActionButton("Signer Contrat", UiTheme.SuccessGreen, 155);
                btnCreerContrat.Location = new Point(775, 30);
                btnCreerContrat.Click += BtnCreerContrat_Click;

                // Ligne 2 : Clôture / Retour véhicule
                var sep = new Label { BorderStyle = BorderStyle.Fixed3D, Location = new Point(16, 78), Size = new Size(920, 2) };

                var lblRetDate = new Label { Text = "Date retour effective :", Font = UiTheme.BoldFont, ForeColor = UiTheme.TextSecondary, Location = new Point(16, 90), AutoSize = true };
                dtpRetourEffectif = new DateTimePicker { Location = new Point(16, 112), Width = 160, Format = DateTimePickerFormat.Short, Font = UiTheme.RegularFont };

                var lblKmRet = new Label { Text = "Kilométrage retour :", Font = UiTheme.BoldFont, ForeColor = UiTheme.TextSecondary, Location = new Point(195, 90), AutoSize = true };
                numKmRetour = new NumericUpDown { Location = new Point(195, 112), Width = 150, Maximum = 2000000, Increment = 50, Font = UiTheme.RegularFont };

                btnCloturer = UiTheme.CreateActionButton("Clôturer / Retour Véhicule", UiTheme.PrimaryBlue, 210);
                btnCloturer.Location = new Point(365, 108);
                btnCloturer.Click += BtnCloturer_Click;

                btnExporterHtml = UiTheme.CreateActionButton("Imprimer / Contrat HTML", Color.FromArgb(124, 58, 237), 205);
                btnExporterHtml.Location = new Point(590, 108);
                btnExporterHtml.Click += BtnExporterHtml_Click;

                formCard.Controls.AddRange(new Control[]
                {
                    lblRes, cmbReservations, lblAgent, cmbAgents, lblCaution, numCaution, btnCreerContrat,
                    sep, lblRetDate, dtpRetourEffectif, lblKmRet, numKmRetour, btnCloturer, btnExporterHtml
                });
                layout.Controls.Add(formCard, 0, 0);
            }
            else
            {
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            }

            var listCard = UiTheme.CreateCardPanel();
            listCard.Dock = DockStyle.Fill;

            if (!isAgent)
            {
                var topBar = new Panel { Dock = DockStyle.Top, Height = 44 };
                var lblInfo = new Label { Text = "Vos contrats de location :", Font = UiTheme.SectionFont, ForeColor = UiTheme.TextPrimary, Location = new Point(0, 10), AutoSize = true };
                btnExporterHtml = UiTheme.CreateActionButton("Télécharger / Imprimer Contrat", UiTheme.PrimaryBlue, 240);
                btnExporterHtml.Location = new Point(250, 4);
                btnExporterHtml.Enabled = false;
                btnExporterHtml.Click += BtnExporterHtml_Click;
                topBar.Controls.AddRange(new Control[] { lblInfo, btnExporterHtml });
                listCard.Controls.Add(topBar);
            }

            dgvContrats = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(dgvContrats);
            dgvContrats.CellClick += DgvContrats_CellClick;

            listCard.Controls.Add(dgvContrats);
            layout.Controls.Add(listCard, 0, isAgent ? 1 : 0);
            Controls.Add(layout);

            UpdateButtonsState();
        }

        public void ReloadCombos(int? preselectReservationId = null)
        {
            if (!UserSession.IsAgent) return;

            var eligible = _contratService.GetReservationsEligiblesPourContrat()
                .Select(r => new ResComboItem
                {
                    Id = r.Id,
                    Label = $"#{r.Id} • {r.Client.Prenom} {r.Client.Nom} — {r.Vehicule.Marque} {r.Vehicule.Modele} ({r.DateDebut:dd/MM}-{r.DateFin:dd/MM})"
                }).ToList();

            cmbReservations.DataSource = eligible;
            if (preselectReservationId.HasValue)
            {
                var match = eligible.FirstOrDefault(x => x.Id == preselectReservationId.Value);
                if (match != null) cmbReservations.SelectedItem = match;
            }

            var agents = _clientService.GetAllAgents()
                .Select(a => new AgentComboItem { Id = a.Id, Label = $"{a.Prenom} {a.Nom} ({a.Matricule})" })
                .ToList();
            cmbAgents.DataSource = agents;
            if (UserSession.CurrentAgent != null)
            {
                var current = agents.FirstOrDefault(a => a.Id == UserSession.CurrentAgent.Id);
                if (current != null) cmbAgents.SelectedItem = current;
            }
        }

        public void LoadData()
        {
            int? clientFilter = UserSession.IsClient ? UserSession.CurrentClient?.Id : null;
            var list = _contratService.GetContrats(clientFilter);

            dgvContrats.DataSource = list.Select(c => new
            {
                c.Id,
                DateSignature = c.DateSignature.ToString("dd/MM/yyyy"),
                Client = $"{c.Reservation.Client.Prenom} {c.Reservation.Client.Nom}",
                Vehicule = $"{c.Reservation.Vehicule.Marque} {c.Reservation.Vehicule.Modele} ({c.Reservation.Vehicule.Immatriculation})",
                Agent = $"{c.Agent.Prenom} {c.Agent.Nom}",
                KmDepart = c.KilometrageDepart,
                KmRetour = c.KilometrageRetour.HasValue ? c.KilometrageRetour.Value.ToString() : "—",
                Caution = $"{c.Caution:N2} DT",
                MontantTotal = $"{c.MontantTotal:N2} DT",
                Statut = c.EstCloture ? "Clôturé" : "En cours"
            }).ToList();
        }

        private void DgvContrats_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = dgvContrats.Rows[e.RowIndex];
            _selectedContratId = Convert.ToInt32(row.Cells["Id"].Value);
            _selectedKmDepart = Convert.ToInt32(row.Cells["KmDepart"].Value);
            if (UserSession.IsAgent && numKmRetour != null)
            {
                numKmRetour.Value = _selectedKmDepart + 100;
            }
            UpdateButtonsState();
        }

        private void BtnCreerContrat_Click(object? sender, EventArgs e)
        {
            if (cmbReservations.SelectedItem is not ResComboItem res || cmbAgents.SelectedItem is not AgentComboItem agent)
            {
                MessageBox.Show("Aucune réservation confirmée disponible pour créer un contrat.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var contrat = _contratService.CreerContrat(res.Id, agent.Id, numCaution.Value);
                ReloadCombos();
                LoadData();
                _onDataChanged();
                MessageBox.Show($"Contrat N° {contrat.Id:D4} signé ! Le véhicule est maintenant au statut Loué.", "Contrat Créé", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Erreur Contrat", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnCloturer_Click(object? sender, EventArgs e)
        {
            if (!_selectedContratId.HasValue) return;
            try
            {
                var contrat = _contratService.CloturerContrat(_selectedContratId.Value, dtpRetourEffectif.Value, (int)numKmRetour.Value);
                _selectedContratId = null;
                ReloadCombos();
                LoadData();
                _onDataChanged();
                UpdateButtonsState();
                MessageBox.Show($"Contrat clôturé ! Montant final : {contrat.MontantTotal:N2} DT.\nLe véhicule est de nouveau Disponible.", "Retour Enregistré", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Clôture impossible", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnExporterHtml_Click(object? sender, EventArgs e)
        {
            if (!_selectedContratId.HasValue) return;
            try
            {
                string path = _contratService.ExportContratHtml(_selectedContratId.Value);
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Erreur d'export", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateButtonsState()
        {
            bool hasSel = _selectedContratId.HasValue;
            if (btnCloturer != null) btnCloturer.Enabled = hasSel;
            if (btnExporterHtml != null) btnExporterHtml.Enabled = hasSel;
        }
    }
}
