using System;
using System.Collections.Generic;
using System.Linq;
using GestionLocationVoitures.Data;
using GestionLocationVoitures.Models;

namespace GestionLocationVoitures.Services
{
    public class VehiculeService
    {
        public List<Vehicule> GetVehicules(string? search = null, StatutVehicule? statutFilter = null)
        {
            using var db = new AppDbContext();
            var query = db.Vehicules.AsQueryable();

            if (statutFilter.HasValue)
            {
                query = query.Where(v => v.Statut == statutFilter.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim().ToLower();
                query = query.Where(v =>
                    v.Immatriculation.ToLower().Contains(term) ||
                    v.Marque.ToLower().Contains(term) ||
                    v.Modele.ToLower().Contains(term));
            }

            return query.OrderBy(v => v.Marque).ThenBy(v => v.Modele).ToList();
        }

        public Vehicule AddVehicule(string immatriculation, string marque, string modele, int kilometrage, decimal prixParJour)
        {
            ValidateVehiculeInputs(immatriculation, marque, modele, kilometrage, prixParJour);

            using var db = new AppDbContext();
            string plate = immatriculation.Trim().ToUpper();

            if (db.Vehicules.Any(v => v.Immatriculation.ToUpper() == plate))
                throw new InvalidOperationException($"Un véhicule avec l'immatriculation '{plate}' existe déjà.");

            var vehicule = new Vehicule(0, plate, marque.Trim(), modele.Trim(), kilometrage, prixParJour);
            db.Vehicules.Add(vehicule);
            db.SaveChanges();
            return vehicule;
        }

        public void UpdateVehicule(int id, string immatriculation, string marque, string modele, int kilometrage, decimal prixParJour, StatutVehicule statut)
        {
            ValidateVehiculeInputs(immatriculation, marque, modele, kilometrage, prixParJour);

            using var db = new AppDbContext();
            var vehicule = db.Vehicules.Find(id)
                ?? throw new InvalidOperationException("Véhicule introuvable.");

            string plate = immatriculation.Trim().ToUpper();
            if (db.Vehicules.Any(v => v.Id != id && v.Immatriculation.ToUpper() == plate))
                throw new InvalidOperationException($"L'immatriculation '{plate}' est déjà attribuée à un autre véhicule.");

            vehicule.Immatriculation = plate;
            vehicule.Marque = marque.Trim();
            vehicule.Modele = modele.Trim();
            vehicule.Kilometrage = kilometrage;
            vehicule.PrixParJour = prixParJour;
            vehicule.Statut = statut;

            db.SaveChanges();
        }

        public void DeleteVehicule(int id)
        {
            using var db = new AppDbContext();
            var vehicule = db.Vehicules.Find(id)
                ?? throw new InvalidOperationException("Véhicule introuvable.");

            if (db.Reservations.Any(r => r.Vehicule.Id == id))
                throw new InvalidOperationException("Impossible de supprimer ce véhicule : il est lié à une ou plusieurs réservations.");

            db.Vehicules.Remove(vehicule);
            db.SaveChanges();
        }

        private static void ValidateVehiculeInputs(string immatriculation, string marque, string modele, int kilometrage, decimal prixParJour)
        {
            if (string.IsNullOrWhiteSpace(immatriculation) || string.IsNullOrWhiteSpace(marque) || string.IsNullOrWhiteSpace(modele))
                throw new ArgumentException("L'immatriculation, la marque et le modèle sont obligatoires.");

            if (kilometrage < 0)
                throw new ArgumentException("Le kilométrage ne peut pas être négatif.");

            if (prixParJour <= 0)
                throw new ArgumentException("Le prix par jour doit être supérieur à 0 DT.");
        }
    }
}