using System;
using System.Drawing;
using System.Windows.Forms;

namespace GestionLocationVoitures.Utils
{
    public static class UiTheme
    {
        // Palette moderne (Slate / Navy + Accent Bleu & Émeraude)
        public static readonly Color SidebarBg = Color.FromArgb(15, 23, 42);        // #0F172A
        public static readonly Color SidebarHover = Color.FromArgb(30, 41, 59);     // #1E293B
        public static readonly Color SidebarActive = Color.FromArgb(37, 99, 235);   // #2563EB
        public static readonly Color MainBg = Color.FromArgb(241, 245, 249);        // #F1F5F9
        public static readonly Color CardBg = Color.White;
        public static readonly Color BorderColor = Color.FromArgb(226, 232, 240);   // #E2E8F0

        public static readonly Color TextPrimary = Color.FromArgb(15, 23, 42);      // #0F172A
        public static readonly Color TextSecondary = Color.FromArgb(100, 116, 139); // #64748B

        public static readonly Color PrimaryBlue = Color.FromArgb(37, 99, 235);     // #2563EB
        public static readonly Color SuccessGreen = Color.FromArgb(22, 163, 74);    // #16A34A
        public static readonly Color WarningAmber = Color.FromArgb(217, 119, 6);    // #D97706
        public static readonly Color DangerRed = Color.FromArgb(220, 38, 38);       // #DC2626
        public static readonly Color NeutralSlate = Color.FromArgb(71, 85, 105);    // #475569

        // Polices
        public static readonly Font TitleFont = new Font("Segoe UI", 15F, FontStyle.Bold);
        public static readonly Font SectionFont = new Font("Segoe UI", 10.5F, FontStyle.Bold);
        public static readonly Font RegularFont = new Font("Segoe UI", 9.5F, FontStyle.Regular);
        public static readonly Font BoldFont = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        public static readonly Font SmallFont = new Font("Segoe UI", 8.5F, FontStyle.Regular);

        public static Panel CreateCardPanel()
        {
            var panel = new Panel
            {
                BackColor = CardBg,
                Padding = new Padding(14)
            };
            panel.Paint += (s, e) =>
            {
                using var pen = new Pen(BorderColor, 1);
                e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
            };
            return panel;
        }

        public static Button CreateActionButton(string text, Color bgColor, int width = 135)
        {
            var btn = new Button
            {
                Text = text,
                BackColor = bgColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = BoldFont,
                Size = new Size(width, 34),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        public static void StyleDataGridView(DataGridView dgv)
        {
            dgv.BackgroundColor = CardBg;
            dgv.BorderStyle = BorderStyle.None;
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgv.GridColor = BorderColor;
            dgv.EnableHeadersVisualStyles = false;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.AllowUserToResizeRows = false;
            dgv.ReadOnly = true;
            dgv.MultiSelect = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.RowHeadersVisible = false;
            dgv.RowTemplate.Height = 34;

            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dgv.ColumnHeadersHeight = 38;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = TextSecondary;
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            dgv.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 6, 0);

            dgv.DefaultCellStyle.BackColor = CardBg;
            dgv.DefaultCellStyle.ForeColor = TextPrimary;
            dgv.DefaultCellStyle.Font = RegularFont;
            dgv.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
            dgv.DefaultCellStyle.SelectionForeColor = Color.FromArgb(30, 58, 138);

            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 251, 252);

            dgv.CellFormatting += Dgv_StatusBadgeFormatting;
        }

        private static void Dgv_StatusBadgeFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (sender is not DataGridView dgv || e.Value == null) return;
            string colName = dgv.Columns[e.ColumnIndex].Name;
            if (!colName.Contains("Statut", StringComparison.OrdinalIgnoreCase) &&
                !colName.Contains("Etat", StringComparison.OrdinalIgnoreCase))
                return;

            string val = e.Value.ToString() ?? string.Empty;
            e.CellStyle!.Font = BoldFont;

            switch (val)
            {
                case "Disponible":
                case "Confirmee":
                case "Confirmée":
                case "Terminé":
                    e.CellStyle.BackColor = Color.FromArgb(220, 252, 231);
                    e.CellStyle.ForeColor = Color.FromArgb(21, 128, 61);
                    break;

                case "Reserve":
                case "Réservé":
                case "EnAttente":
                case "En attente":
                    e.CellStyle.BackColor = Color.FromArgb(254, 243, 199);
                    e.CellStyle.ForeColor = Color.FromArgb(180, 83, 9);
                    break;

                case "Loue":
                case "Loué":
                case "En cours":
                case "Clôturé":
                    e.CellStyle.BackColor = Color.FromArgb(219, 234, 254);
                    e.CellStyle.ForeColor = Color.FromArgb(29, 78, 216);
                    break;

                case "EnMaintenance":
                case "En maintenance":
                case "Annulee":
                case "Annulée":
                    e.CellStyle.BackColor = Color.FromArgb(254, 226, 226);
                    e.CellStyle.ForeColor = Color.FromArgb(185, 28, 28);
                    break;
            }
        }
    }
}