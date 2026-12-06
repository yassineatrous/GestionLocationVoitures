using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using GestionLocationVoitures.Data;
using GestionLocationVoitures.Models;

namespace GestionLocationVoitures.Services
{
    public class ReservationService
    {
        public List<Reservation> GetReservations(int? clientIdFilter = null, StatutReservation? statutFilter = null, string? search = null)
        {
            using var db = new AppDbContext();
            var query = db.Reservations
                .Include(r => r.Client)
                .Include(r => r.Vehicule)
                .AsQueryable();

            if (clientIdFilter.HasValue)
                query = query.Where(r => r.Client.Id == clientIdFilter.Value);

            if (statutFilter.HasValue)
                query = query.Where(r => r.Statut == statutFilter.Value);

            var list = query.OrderByDescending(r => r.Id).ToList();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim().ToLower();
                list = list.Where(r =>
                    $"{r.Client.Prenom} {r.Client.Nom}".ToLower().Contains(term) ||
                    $"{r.Vehicule.Marque} {r.Vehicule.Modele} {r.Vehicule.Immatriculation}".ToLower().Contains(term))
                    .ToList();
            }

            return list;
        }

        public Reservation CreateReservation(int clientId, int vehiculeId, DateTime dateDebut, DateTime dateFin)
        {
            if (dateFin.Date < dateDebut.Date)
                throw new ArgumentException("La date de fin doit être postérieure ou égale à la date de début.");

            using var db = new AppDbContext();
            var client = db.Clients.Find(clientId)
                ?? throw new InvalidOperationException("Client introuvable.");
            var vehicule = db.Vehicules.Find(vehiculeId)
                ?? throw new InvalidOperationException("Véhicule introuvable.");

            if (vehicule.Statut == StatutVehicule.EnMaintenance)
                throw new InvalidOperationException("Ce véhicule est actuellement en maintenance.");

            var conflit = TrouverConflit(db, vehiculeId, dateDebut, dateFin);
            if (conflit != null)
            {
                throw new InvalidOperationException(
                    $"Conflit de dates : ce véhicule est déjà réservé du {conflit.DateDebut:dd/MM/yyyy} au {conflit.DateFin:dd/MM/yyyy}.");
            }

            var reservation = new Reservation(0, client, vehicule, dateDebut.Date, dateFin.Date);
            db.Reservations.Add(reservation);
            db.SaveChanges();
            return reservation;
        }

        public void ConfirmerReservation(int reservationId)
        {
            using var db = new AppDbContext();
            var res = db.Reservations
                .Include(r => r.Vehicule)
                .FirstOrDefault(r => r.Id == reservationId)
                ?? throw new InvalidOperationException("Réservation introuvable.");

            if (res.Statut == StatutReservation.Confirmee)
                throw new InvalidOperationException("Cette réservation est déjà confirmée.");

            if (res.Statut == StatutReservation.Annulee)
                throw new InvalidOperationException("Impossible de confirmer une réservation annulée.");

            var conflit = TrouverConflit(db, res.Vehicule.Id, res.DateDebut, res.DateFin, reservationId);
            if (conflit != null)
            {
                throw new InvalidOperationException(
                    $"Impossible de confirmer : conflit avec la réservation #{conflit.Id} ({conflit.DateDebut:dd/MM/yyyy} - {conflit.DateFin:dd/MM/yyyy}).");
            }

            res.Confirmer();
            db.SaveChanges();
        }

        public void AnnulerReservation(int reservationId, int? restrictToClientId = null)
        {
            using var db = new AppDbContext();
            var res = db.Reservations
                .Include(r => r.Client)
                .Include(r => r.Vehicule)
                .FirstOrDefault(r => r.Id == reservationId)
                ?? throw new InvalidOperationException("Réservation introuvable.");

            if (restrictToClientId.HasValue && res.Client.Id != restrictToClientId.Value)
                throw new UnauthorizedAccessException("Vous ne pouvez annuler que vos propres réservations.");

            if (db.ContratsLocation.Any(c => c.Reservation.Id == reservationId))
                throw new InvalidOperationException("Impossible d'annuler : un contrat de location a déjà été signé pour cette réservation.");

            res.Annuler();
            db.SaveChanges();
        }

        public void DeleteReservation(int reservationId)
        {
            using var db = new AppDbContext();
            var res = db.Reservations
                .Include(r => r.Vehicule)
                .FirstOrDefault(r => r.Id == reservationId)
                ?? throw new InvalidOperationException("Réservation introuvable.");

            if (db.ContratsLocation.Any(c => c.Reservation.Id == reservationId))
                throw new InvalidOperationException("Impossible de supprimer : un contrat de location est lié à cette réservation.");

            if (res.Statut == StatutReservation.Confirmee && res.Vehicule.Statut == StatutVehicule.Reserve)
            {
                res.Vehicule.Statut = StatutVehicule.Disponible;
            }

            db.Reservations.Remove(res);
            db.SaveChanges();
        }

        private static Reservation? TrouverConflit(AppDbContext db, int vehiculeId, DateTime debut, DateTime fin, int? ignoreReservationId = null)
        {
            return db.Reservations
                .Include(r => r.Vehicule)
                .Where(r => r.Vehicule.Id == vehiculeId
                         && r.Statut == StatutReservation.Confirmee
                         && (!ignoreReservationId.HasValue || r.Id != ignoreReservationId.Value))
                .AsEnumerable()
                .FirstOrDefault(r => debut.Date <= r.DateFin.Date && fin.Date >= r.DateDebut.Date);
        }
    }
}