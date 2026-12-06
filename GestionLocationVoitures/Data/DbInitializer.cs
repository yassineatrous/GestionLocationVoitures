using GestionLocationVoitures.Models;
using GestionLocationVoitures.Utils;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;

namespace GestionLocationVoitures.Data
{
    public static class DbInitializer
    {
        public static void Initialize()
        {
            using var db = new AppDbContext();
            db.Database.Migrate();
            if (!db.Agents.Any())
            {
                var a1 = new Agent(0, "Latrous", "Yassine", "22 110 220", "yassine@agence-auto.tn", "AG-001", "Responsable Agence")
                {
                    MotDePasseHash = PasswordHelper.Hash("admin123")
                };
                var a2 = new Agent(0, "Chafei", "Rayen", "55 330 440", "rayen@agence-auto.tn", "AG-002", "Conseiller Location")
                {
                    MotDePasseHash = PasswordHelper.Hash("agent123")
                };
                db.Agents.AddRange(a1, a2);
                db.SaveChanges();
            }

            if (!db.Clients.Any())
            {
                var c1 = new Client(0, "Ben Ali", "Sami", "20 451 890", "sami.benali@email.tn", "TN-884120")
                {
                    MotDePasseHash = PasswordHelper.Hash("client123")
                };
                var c2 = new Client(0, "Trabelsi", "Amira", "52 789 123", "amira.trabelsi@email.tn", "TN-992341")
                {
                    MotDePasseHash = PasswordHelper.Hash("client123")
                };
                db.Clients.AddRange(c1, c2);
                db.SaveChanges();
            }

            if (!db.Vehicules.Any())
            {
                var golf = new Vehicule(0, "215 TUN 4821", "Volkswagen", "Golf 8", 42500, 140m);
                var peugeot = new Vehicule(0, "228 TUN 1904", "Peugeot", "208 GT", 28900, 105m);
                var clio = new Vehicule(0, "231 TUN 7740", "Renault", "Clio 5", 19400, 95m);
                var tucson = new Vehicule(0, "219 TUN 6310", "Hyundai", "Tucson", 61200, 185m);

                // Exemple d'historique d'entretien terminé sur la Tucson
                tucson.HistoriqueEntretiens.Add(
                    new Entretien(0, DateTime.Today.AddDays(-12), "Vidange & Filtres", 240m, "Entretien périodique 60 000 km effectué.")
                );

                db.Vehicules.AddRange(golf, peugeot, clio, tucson);
                db.SaveChanges();
            }

            if (!db.Reservations.Any())
            {
                var client1 = db.Clients.First();
                var client2 = db.Clients.OrderBy(c => c.Id).Skip(1).FirstOrDefault() ?? client1;
                var vehicule1 = db.Vehicules.First(v => v.Statut == StatutVehicule.Disponible);
                var vehicule2 = db.Vehicules.Where(v => v.Statut == StatutVehicule.Disponible).Skip(1).FirstOrDefault() ?? vehicule1;

                var res1 = new Reservation(0, client1, vehicule1, DateTime.Today, DateTime.Today.AddDays(3));
                res1.Confirmer();

                var res2 = new Reservation(0, client2, vehicule2, DateTime.Today.AddDays(2), DateTime.Today.AddDays(5));

                db.Reservations.AddRange(res1, res2);
                db.SaveChanges();
            }
        }
    }
}
