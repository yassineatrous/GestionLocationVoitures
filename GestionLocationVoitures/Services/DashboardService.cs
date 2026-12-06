using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using GestionLocationVoitures.Data;
using GestionLocationVoitures.Models;

namespace GestionLocationVoitures.Services
{
    public class DashboardStats
    {
        public int TotalClients { get; set; }
        public int TotalVehicules { get; set; }
        public int VehiculesDisponibles { get; set; }
        public int VehiculesReserves { get; set; }
        public int VehiculesLoues { get; set; }
        public int VehiculesMaintenance { get; set; }
        public int ReservationsEnAttente { get; set; }
        public int ReservationsConfirmees { get; set; }
        public int ContratsEnCours { get; set; }
        public int ContratsClotures { get; set; }
        public decimal ChiffreAffairesContrats { get; set; }
        public decimal RevenuPrevisionnelReservations { get; set; }
        public decimal CoutTotalEntretiens { get; set; }
        public double TauxOccupationPourcent { get; set; }
    }

    public class DashboardService
    {
        public DashboardStats GetStats()
        {
            using var db = new AppDbContext();
            var vehicules = db.Vehicules.ToList();
            var reservations = db.Reservations.Include(r => r.Vehicule).ToList();
            var contrats = db.ContratsLocation.ToList();
            var entretiens = db.Entretiens.ToList();

            int totalVeh = vehicules.Count;
            int dispo = vehicules.Count(v => v.Statut == StatutVehicule.Disponible);
            int reserves = vehicules.Count(v => v.Statut == StatutVehicule.Reserve);
            int loues = vehicules.Count(v => v.Statut == StatutVehicule.Loue);
            int maint = vehicules.Count(v => v.Statut == StatutVehicule.EnMaintenance);

            double tauxOccupation = totalVeh > 0
                ? ((double)(reserves + loues) / totalVeh) * 100.0
                : 0.0;

            decimal caContrats = contrats.Sum(c => c.MontantTotal);
            decimal revPrevisionnel = reservations
                .Where(r => r.Statut == StatutReservation.Confirmee)
                .Sum(r => r.CalculerDureeJours() * r.Vehicule.PrixParJour);

            return new DashboardStats
            {
                TotalClients = db.Clients.Count(),
                TotalVehicules = totalVeh,
                VehiculesDisponibles = dispo,
                VehiculesReserves = reserves,
                VehiculesLoues = loues,
                VehiculesMaintenance = maint,
                ReservationsEnAttente = reservations.Count(r => r.Statut == StatutReservation.EnAttente),
                ReservationsConfirmees = reservations.Count(r => r.Statut == StatutReservation.Confirmee),
                ContratsEnCours = contrats.Count(c => !c.EstCloture),
                ContratsClotures = contrats.Count(c => c.EstCloture),
                ChiffreAffairesContrats = caContrats,
                RevenuPrevisionnelReservations = revPrevisionnel,
                CoutTotalEntretiens = entretiens.Sum(e => e.Cout),
                TauxOccupationPourcent = tauxOccupation
            };
        }
    }
}