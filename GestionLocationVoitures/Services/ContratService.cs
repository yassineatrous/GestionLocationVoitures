using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.EntityFrameworkCore;
using GestionLocationVoitures.Data;
using GestionLocationVoitures.Models;

namespace GestionLocationVoitures.Services
{
    public class ContratService
    {
        public List<ContratLocation> GetContrats(int? clientIdFilter = null, bool? estClotureFilter = null)
        {
            using var db = new AppDbContext();
            var query = db.ContratsLocation
                .Include(c => c.Agent)
                .Include(c => c.Reservation)
                    .ThenInclude(r => r.Client)
                .Include(c => c.Reservation)
                    .ThenInclude(r => r.Vehicule)
                .AsQueryable();

            if (clientIdFilter.HasValue)
                query = query.Where(c => c.Reservation.Client.Id == clientIdFilter.Value);

            if (estClotureFilter.HasValue)
                query = query.Where(c => c.EstCloture == estClotureFilter.Value);

            return query.OrderByDescending(c => c.Id).ToList();
        }

        public List<Reservation> GetReservationsEligiblesPourContrat()
        {
            using var db = new AppDbContext();
            var reservationsAvecContrat = db.ContratsLocation
                .Select(c => c.Reservation.Id)
                .ToList();

            return db.Reservations
                .Include(r => r.Client)
                .Include(r => r.Vehicule)
                .Where(r => r.Statut == StatutReservation.Confirmee && !reservationsAvecContrat.Contains(r.Id))
                .OrderBy(r => r.DateDebut)
                .ToList();
        }

        public ContratLocation CreerContrat(int reservationId, int agentId, decimal caution)
        {
            if (caution < 0)
                throw new ArgumentException("La caution ne peut pas être négative.");

            using var db = new AppDbContext();
            var reservation = db.Reservations
                .Include(r => r.Client)
                .Include(r => r.Vehicule)
                .FirstOrDefault(r => r.Id == reservationId)
                ?? throw new InvalidOperationException("Réservation introuvable.");

            if (db.ContratsLocation.Any(c => c.Reservation.Id == reservationId))
                throw new InvalidOperationException("Un contrat existe déjà pour cette réservation.");

            var agent = db.Agents.Find(agentId)
                ?? throw new InvalidOperationException("Agent introuvable.");

            var contrat = new ContratLocation(0, reservation, agent, caution);
            db.ContratsLocation.Add(contrat);
            db.SaveChanges();
            return contrat;
        }

        public ContratLocation CloturerContrat(int contratId, DateTime dateRetourEffective, int kilometrageRetour)
        {
            using var db = new AppDbContext();
            var contrat = db.ContratsLocation
                .Include(c => c.Agent)
                .Include(c => c.Reservation)
                    .ThenInclude(r => r.Client)
                .Include(c => c.Reservation)
                    .ThenInclude(r => r.Vehicule)
                .FirstOrDefault(c => c.Id == contratId)
                ?? throw new InvalidOperationException("Contrat introuvable.");

            if (contrat.EstCloture)
                throw new InvalidOperationException("Ce contrat est déjà clôturé.");

            if (kilometrageRetour < contrat.KilometrageDepart)
                throw new ArgumentException($"Le kilométrage de retour ({kilometrageRetour} km) ne peut pas être inférieur au kilométrage de départ ({contrat.KilometrageDepart} km).");

            contrat.CloturerContrat(dateRetourEffective, kilometrageRetour);
            db.SaveChanges();
            return contrat;
        }

        public string ExportContratHtml(int contratId)
        {
            using var db = new AppDbContext();
            var c = db.ContratsLocation
                .Include(x => x.Agent)
                .Include(x => x.Reservation)
                    .ThenInclude(r => r.Client)
                .Include(x => x.Reservation)
                    .ThenInclude(r => r.Vehicule)
                .FirstOrDefault(x => x.Id == contratId)
                ?? throw new InvalidOperationException("Contrat introuvable.");

            int duree = c.Reservation.CalculerDureeJours();
            decimal montantBase = duree * c.Reservation.Vehicule.PrixParJour;
            decimal penaliteRetard = Math.Max(0, c.MontantTotal - montantBase);

            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html lang='fr'><head><meta charset='UTF-8'>");
            sb.AppendLine($"<title>Contrat de Location #{c.Id}</title>");
            sb.AppendLine("<style>");
            sb.AppendLine("body { font-family: 'Segoe UI', Arial, sans-serif; color: #1e293b; max-width: 800px; margin: 30px auto; padding: 30px; border: 1px solid #cbd5e1; }");
            sb.AppendLine(".header { display: flex; justify-content: space-between; border-bottom: 2px solid #2563eb; padding-bottom: 15px; margin-bottom: 25px; }");
            sb.AppendLine("h1 { color: #0f172a; margin: 0; font-size: 22px; }");
            sb.AppendLine(".badge { padding: 5px 12px; border-radius: 4px; font-weight: bold; font-size: 13px; background: #dbeafe; color: #1d4ed8; }");
            sb.AppendLine(".grid { display: grid; grid-template-columns: 1fr 1fr; gap: 20px; margin-bottom: 20px; }");
            sb.AppendLine(".box { background: #f8fafc; padding: 15px; border-radius: 6px; border: 1px solid #e2e8f0; }");
            sb.AppendLine(".box h3 { margin-top: 0; color: #2563eb; font-size: 14px; text-transform: uppercase; }");
            sb.AppendLine("table { width: 100%; border-collapse: collapse; margin-top: 15px; }");
            sb.AppendLine("th, td { padding: 10px; border-bottom: 1px solid #e2e8f0; text-align: left; }");
            sb.AppendLine("th { background: #f1f5f9; }");
            sb.AppendLine(".total { font-size: 18px; font-weight: bold; color: #0f172a; text-align: right; margin-top: 20px; }");
            sb.AppendLine("</style></head><body>");

            sb.AppendLine("<div class='header'>");
            sb.AppendLine($"<div><h1>CONTRAT DE LOCATION N° {c.Id:D4}</h1><p>Signé le {c.DateSignature:dd/MM/yyyy à HH:mm}</p></div>");
            sb.AppendLine($"<div><span class='badge'>{(c.EstCloture ? "CLÔTURÉ" : "EN COURS")}</span></div>");
            sb.AppendLine("</div>");

            sb.AppendLine("<div class='grid'>");
            sb.AppendLine("<div class='box'><h3>Locataire (Client)</h3>");
            sb.AppendLine($"<p><strong>Nom :</strong> {c.Reservation.Client.Prenom} {c.Reservation.Client.Nom}<br>");
            sb.AppendLine($"<strong>Permis :</strong> {c.Reservation.Client.NumeroPermis}<br>");
            sb.AppendLine($"<strong>Téléphone :</strong> {c.Reservation.Client.Telephone}<br>");
            sb.AppendLine($"<strong>Email :</strong> {c.Reservation.Client.Email}</p></div>");

            sb.AppendLine("<div class='box'><h3>Véhicule & Agent</h3>");
            sb.AppendLine($"<p><strong>Véhicule :</strong> {c.Reservation.Vehicule.Marque} {c.Reservation.Vehicule.Modele}<br>");
            sb.AppendLine($"<strong>Immatriculation :</strong> {c.Reservation.Vehicule.Immatriculation}<br>");
            sb.AppendLine($"<strong>Agent responsable :</strong> {c.Agent.Prenom} {c.Agent.Nom} ({c.Agent.Matricule})</p></div>");
            sb.AppendLine("</div>");

            sb.AppendLine("<table><tr><th>Détail</th><th>Valeur</th></tr>");
            sb.AppendLine($"<tr><td>Période prévue</td><td>Du {c.Reservation.DateDebut:dd/MM/yyyy} au {c.Reservation.DateFin:dd/MM/yyyy} ({duree} jour(s))</td></tr>");
            sb.AppendLine($"<tr><td>Kilométrage départ</td><td>{c.KilometrageDepart:N0} km</td></tr>");
            sb.AppendLine($"<tr><td>Kilométrage retour</td><td>{(c.KilometrageRetour.HasValue ? $"{c.KilometrageRetour.Value:N0} km" : "En cours")}</td></tr>");
            sb.AppendLine($"<tr><td>Date retour effective</td><td>{(c.DateRetourEffective.HasValue ? c.DateRetourEffective.Value.ToString("dd/MM/yyyy") : "En cours")}</td></tr>");
            sb.AppendLine($"<tr><td>Tarif journalier</td><td>{c.Reservation.Vehicule.PrixParJour:N2} DT / jour</td></tr>");
            sb.AppendLine($"<tr><td>Caution déposée</td><td>{c.Caution:N2} DT</td></tr>");
            if (penaliteRetard > 0)
                sb.AppendLine($"<tr><td>Pénalité de retard (50 DT/jour)</td><td>{penaliteRetard:N2} DT</td></tr>");
            sb.AppendLine("</table>");

            sb.AppendLine($"<div class='total'>MONTANT TOTAL : {c.MontantTotal:N2} DT</div>");
            sb.AppendLine("<p style='margin-top:40px; font-size:12px; color:#64748b;'>Document généré automatiquement par Gestion de Location de Voitures.</p>");
            sb.AppendLine("</body></html>");

            string exportsDir = Path.Combine(AppContext.BaseDirectory, "ContratsExportes");
            Directory.CreateDirectory(exportsDir);
            string filePath = Path.Combine(exportsDir, $"Contrat_{c.Id:D4}_{c.Reservation.Client.Nom}.html");
            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
            return filePath;
        }
    }
}