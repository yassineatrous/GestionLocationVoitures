using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GestionLocationVoitures.Services;
using GestionLocationVoitures.Utils;

namespace GestionLocationVoitures.Forms.Controls
{
    public class EntretiensControl : UserControl
    {
        private readonly EntretienService _entretienService = new();
        private readonly VehiculeService _vehiculeService = new();
        private readonly Action _onDataChanged;
        private int? _selectedVehiculeId;

        private ComboBox cmbVehicules = null!;
        private ComboBox cmbType = null!;
        private DateTimePicker dtpDate = null!;
        private NumericUpDown numCout = null!;
        private TextBox txtNotes = null!;
        private CheckBox chkImmobiliser = null!;
        private Button btnAjouter = null!;
        private Button btnTerminerMaint = null!;
        private DataGridView dgvEntretiens = null!;

        private sealed class VehComboItem
        {
            public int Id { get; init; }
            public string Label { get; init; } = "";
            public override string ToString() => Label;
        }

        public EntretiensControl(Action onDataChanged)
        {
            _onDataChanged = onDataChanged;
            Dock = DockStyle.Fill;
            BackColor = UiTheme.MainBg;
            Padding = new Padding(16);
            InitializeUi();
            ReloadVehicules();
            LoadData();
        }

        private void InitializeUi()
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 175));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var formCard = UiTheme.CreateCardPanel();
            formCard.Dock = DockStyle.Fill;
            formCard.Margin = new Padding(0, 0, 0, 12);

            var lblVeh = new Label { Text = "Véhicule :", Font = UiTheme.BoldFont, ForeColor = UiTheme.TextSecondary, Location = new Point(16, 12), AutoSize = true };
            cmbVehicules = new ComboBox { Location = new Point(16, 34), Width = 280, DropDownStyle = ComboBoxStyle.DropDownList, Font = UiTheme.RegularFont };

            var lblType = new Label { Text = "Type d'entretien :", Font = UiTheme.BoldFont, ForeColor = UiTheme.TextSecondary, Location = new Point(315, 12), AutoSize = true };
            cmbType = new ComboBox { Location = new Point(315, 34), Width = 210, Font = UiTheme.RegularFont };
            cmbType.Items.AddRange(new object[] { "Vidange & Filtres", "Changement Pneus", "Freinage / Plaquettes", "Révision Générale", "Carrosserie / Réparation", "Visite Technique" });
            cmbType.SelectedIndex = 0;

            var lblDate = new Label { Text = "Date :", Font = UiTheme.BoldFont, ForeColor = UiTheme.TextSecondary, Location = new Point(545, 12), AutoSize = true };
            dtpDate = new DateTimePicker { Location = new Point(545, 34), Width = 140, Format = DateTimePickerFormat.Short, Font = UiTheme.RegularFont };

            var lblCout = new Label { Text = "Coût (DT) :", Font = UiTheme.BoldFont, ForeColor = UiTheme.TextSecondary, Location = new Point(705, 12), AutoSize = true };
            numCout = new NumericUpDown { Location = new Point(705, 34), Width = 130, Maximum = 50000, DecimalPlaces = 2, Value = 150, Font = UiTheme.RegularFont };

            var lblNotes = new Label { Text = "Notes / Observations :", Font = UiTheme.BoldFont, ForeColor = UiTheme.TextSecondary, Location = new Point(16, 70), AutoSize = true };
            txtNotes = new TextBox { Location = new Point(16, 92), Width = 420, Font = UiTheme.RegularFont };

            chkImmobiliser = new CheckBox
            {
                Text = "Immobiliser le véhicule (Statut : EnMaintenance)",
                Checked = true,
                Font = UiTheme.BoldFont,
                ForeColor = UiTheme.WarningAmber,
                Location = new Point(455, 93),
                AutoSize = true
            };

            btnAjouter = UiTheme.CreateActionButton("Enregistrer Entretien", UiTheme.SuccessGreen, 180);
            btnAjouter.Location = new Point(16, 128);
            btnAjouter.Click += BtnAjouter_Click;

            btnTerminerMaint = UiTheme.CreateActionButton("Terminer Maintenance (Remettre Disponible)", UiTheme.PrimaryBlue, 310);
            btnTerminerMaint.Location = new Point(210, 128);
            btnTerminerMaint.Enabled = false;
            btnTerminerMaint.Click += BtnTerminerMaint_Click;

            formCard.Controls.AddRange(new Control[]
            {
                lblVeh, cmbVehicules, lblType, cmbType, lblDate, dtpDate, lblCout, numCout,
                lblNotes, txtNotes, chkImmobiliser, btnAjouter, btnTerminerMaint
            });

            var listCard = UiTheme.CreateCardPanel();
            listCard.Dock = DockStyle.Fill;
            dgvEntretiens = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(dgvEntretiens);
            dgvEntretiens.CellClick += DgvEntretiens_CellClick;
            listCard.Controls.Add(dgvEntretiens);

            layout.Controls.Add(formCard, 0, 0);
            layout.Controls.Add(listCard, 0, 1);
            Controls.Add(layout);
        }

        public void ReloadVehicules()
        {
            cmbVehicules.DataSource = _vehiculeService.GetVehicules()
                .Select(v => new VehComboItem
                {
                    Id = v.Id,
                    Label = $"{v.Marque} {v.Modele} [{v.Immatriculation}] ({v.Statut})"
                }).ToList();
        }

        public void LoadData()
        {
            var list = _entretienService.GetAllEntretiens();
            dgvEntretiens.DataSource = list.Select(e => new
            {
                e.Id,
                e.VehiculeId,
                Vehicule = e.VehiculeLabel,
                StatutVehicule = e.StatutVehiculeActuel,
                Date = e.DateEntretien.ToString("dd/MM/yyyy"),
                Type = e.TypeEntretien,
                Cout = $"{e.Cout:N2} DT",
                e.Notes
            }).ToList();

            if (dgvEntretiens.Columns.Contains("VehiculeId"))
                dgvEntretiens.Columns["VehiculeId"]!.Visible = false;
        }

        private void DgvEntretiens_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = dgvEntretiens.Rows[e.RowIndex];
            _selectedVehiculeId = Convert.ToInt32(row.Cells["VehiculeId"].Value);
            string st = row.Cells["StatutVehicule"].Value?.ToString() ?? "";
            btnTerminerMaint.Enabled = st == "EnMaintenance";
        }

        private void BtnAjouter_Click(object? sender, EventArgs e)
        {
            if (cmbVehicules.SelectedItem is not VehComboItem veh) return;
            try
            {
                _entretienService.AjouterEntretien(veh.Id, dtpDate.Value, cmbType.Text, numCout.Value, txtNotes.Text, chkImmobiliser.Checked);
                txtNotes.Clear();
                ReloadVehicules();
                LoadData();
                _onDataChanged();
                MessageBox.Show("Entretien enregistré avec succès.", "Entretien", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Erreur Entretien", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnTerminerMaint_Click(object? sender, EventArgs e)
        {
            if (!_selectedVehiculeId.HasValue) return;
            try
            {
                _entretienService.TerminerMaintenanceVehicule(_selectedVehiculeId.Value);
                _selectedVehiculeId = null;
                btnTerminerMaint.Enabled = false;
                ReloadVehicules();
                LoadData();
                _onDataChanged();
                MessageBox.Show("Maintenance terminée : le véhicule est de nouveau Disponible.", "Statut mis à jour", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Action impossible", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}