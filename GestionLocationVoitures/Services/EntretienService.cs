using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using GestionLocationVoitures.Data;
using GestionLocationVoitures.Models;

namespace GestionLocationVoitures.Services
{
    public class EntretienRowDto
    {
        public int Id { get; set; }
        public int VehiculeId { get; set; }
        public string VehiculeLabel { get; set; } = string.Empty;
        public string StatutVehiculeActuel { get; set; } = string.Empty;
        public DateTime DateEntretien { get; set; }
        public string TypeEntretien { get; set; } = string.Empty;
        public decimal Cout { get; set; }
        public string Notes { get; set; } = string.Empty;
    }

    public class EntretienService
    {
        public List<EntretienRowDto> GetAllEntretiens()
        {
            using var db = new AppDbContext();
            var vehicules = db.Vehicules
                .Include(v => v.HistoriqueEntretiens)
                .ToList();

            var rows = new List<EntretienRowDto>();
            foreach (var v in vehicules)
            {
                foreach (var e in v.HistoriqueEntretiens)
                {
                    rows.Add(new EntretienRowDto
                    {
                        Id = e.Id,
                        VehiculeId = v.Id,
                        VehiculeLabel = $"{v.Marque} {v.Modele} ({v.Immatriculation})",
                        StatutVehiculeActuel = v.Statut.ToString(),
                        DateEntretien = e.DateEntretien,
                        TypeEntretien = e.TypeEntretien,
                        Cout = e.Cout,
                        Notes = e.Notes
                    });
                }
            }

            return rows.OrderByDescending(r => r.DateEntretien).ThenByDescending(r => r.Id).ToList();
        }

        public void AjouterEntretien(int vehiculeId, DateTime dateEntretien, string typeEntretien, decimal cout, string notes, bool immobiliserVehicule)
        {
            if (string.IsNullOrWhiteSpace(typeEntretien))
                throw new ArgumentException("Le type d'entretien est obligatoire.");

            if (cout < 0)
                throw new ArgumentException("Le coût de l'entretien ne peut pas être négatif.");

            using var db = new AppDbContext();
            var vehicule = db.Vehicules
                .Include(v => v.HistoriqueEntretiens)
                .FirstOrDefault(v => v.Id == vehiculeId)
                ?? throw new InvalidOperationException("Véhicule introuvable.");

            if (immobiliserVehicule && (vehicule.Statut == StatutVehicule.Loue || vehicule.Statut == StatutVehicule.Reserve))
                throw new InvalidOperationException("Impossible de mettre ce véhicule en maintenance : il est actuellement loué ou réservé.");

            var entretien = new Entretien(0, dateEntretien.Date, typeEntretien.Trim(), cout, notes.Trim());
            if (immobiliserVehicule)
            {
                vehicule.AjouterEntretien(entretien);
            }
            else
            {
                vehicule.HistoriqueEntretiens.Add(entretien);
            }

            db.SaveChanges();
        }

        public void TerminerMaintenanceVehicule(int vehiculeId)
        {
            using var db = new AppDbContext();
            var vehicule = db.Vehicules.Find(vehiculeId)
                ?? throw new InvalidOperationException("Véhicule introuvable.");

            if (vehicule.Statut != StatutVehicule.EnMaintenance)
                throw new InvalidOperationException("Ce véhicule n'est pas actuellement en maintenance.");

            vehicule.TerminerEntretien();
            db.SaveChanges();
        }
    }
}