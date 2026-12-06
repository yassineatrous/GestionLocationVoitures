using System;
using System.Collections.Generic;
using System.Linq;
using GestionLocationVoitures.Data;
using GestionLocationVoitures.Models;
using GestionLocationVoitures.Utils;

namespace GestionLocationVoitures.Services
{
    public class ClientService
    {
        public Agent? AuthenticateAgent(string matriculeOrEmail, string password)
        {
            if (string.IsNullOrWhiteSpace(matriculeOrEmail) || string.IsNullOrWhiteSpace(password))
                return null;

            using var db = new AppDbContext();
            string idClean = matriculeOrEmail.Trim().ToLower();
            var agent = db.Agents.FirstOrDefault(a =>
                a.Matricule.ToLower() == idClean || a.Email.ToLower() == idClean);

            if (agent == null || !PasswordHelper.Verify(password, agent.MotDePasseHash))
                return null;

            return agent;
        }

        public Client? AuthenticateClient(string emailOrPermis, string password)
        {
            if (string.IsNullOrWhiteSpace(emailOrPermis) || string.IsNullOrWhiteSpace(password))
                return null;

            using var db = new AppDbContext();
            string idClean = emailOrPermis.Trim().ToLower();
            var client = db.Clients.FirstOrDefault(c =>
                c.Email.ToLower() == idClean || c.NumeroPermis.ToLower() == idClean);

            if (client == null || !PasswordHelper.Verify(password, client.MotDePasseHash))
                return null;

            return client;
        }

        public List<Agent> GetAllAgents()
        {
            using var db = new AppDbContext();
            return db.Agents.OrderBy(a => a.Nom).ThenBy(a => a.Prenom).ToList();
        }

        public List<Client> GetAllClients(string? search = null)
        {
            using var db = new AppDbContext();
            var query = db.Clients.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim().ToLower();
                query = query.Where(c =>
                    c.Nom.ToLower().Contains(term) ||
                    c.Prenom.ToLower().Contains(term) ||
                    c.Telephone.ToLower().Contains(term) ||
                    c.Email.ToLower().Contains(term) ||
                    c.NumeroPermis.ToLower().Contains(term));
            }

            return query.OrderBy(c => c.Nom).ThenBy(c => c.Prenom).ToList();
        }

        public Client AddClient(string nom, string prenom, string telephone, string email, string numeroPermis, string motDePasse = "client123")
        {
            ValidateClientInputs(nom, prenom, telephone, email, numeroPermis);

            if (string.IsNullOrWhiteSpace(motDePasse) || motDePasse.Length < 4)
                throw new ArgumentException("Le mot de passe doit contenir au moins 4 caractères.");

            using var db = new AppDbContext();
            string permisClean = numeroPermis.Trim().ToUpper();

            if (db.Clients.Any(c => c.NumeroPermis.ToUpper() == permisClean))
                throw new InvalidOperationException($"Un client avec le permis '{permisClean}' existe déjà.");

            var client = new Client(0, nom.Trim(), prenom.Trim(), telephone.Trim(), email.Trim(), permisClean)
            {
                MotDePasseHash = PasswordHelper.Hash(motDePasse)
            };

            db.Clients.Add(client);
            db.SaveChanges();
            return client;
        }

        public void UpdateClient(int id, string nom, string prenom, string telephone, string email, string numeroPermis)
        {
            ValidateClientInputs(nom, prenom, telephone, email, numeroPermis);

            using var db = new AppDbContext();
            var client = db.Clients.Find(id)
                ?? throw new InvalidOperationException("Client introuvable.");

            string permisClean = numeroPermis.Trim().ToUpper();
            if (db.Clients.Any(c => c.Id != id && c.NumeroPermis.ToUpper() == permisClean))
                throw new InvalidOperationException($"Un autre client utilise déjà le permis '{permisClean}'.");

            client.Nom = nom.Trim();
            client.Prenom = prenom.Trim();
            client.Telephone = telephone.Trim();
            client.Email = email.Trim();
            client.NumeroPermis = permisClean;

            db.SaveChanges();
        }

        public void DeleteClient(int id)
        {
            using var db = new AppDbContext();
            var client = db.Clients.Find(id)
                ?? throw new InvalidOperationException("Client introuvable.");

            if (db.Reservations.Any(r => r.Client.Id == id))
                throw new InvalidOperationException("Impossible de supprimer ce client : il possède un historique de réservations.");

            db.Clients.Remove(client);
            db.SaveChanges();
        }

        private static void ValidateClientInputs(string nom, string prenom, string telephone, string email, string numeroPermis)
        {
            if (string.IsNullOrWhiteSpace(nom) || string.IsNullOrWhiteSpace(prenom))
                throw new ArgumentException("Le nom et le prénom sont obligatoires.");

            if (string.IsNullOrWhiteSpace(telephone))
                throw new ArgumentException("Le numéro de téléphone est obligatoire.");

            if (string.IsNullOrWhiteSpace(email) || !email.Contains('@') || !email.Contains('.'))
                throw new ArgumentException("Veuillez saisir une adresse email valide.");

            if (string.IsNullOrWhiteSpace(numeroPermis))
                throw new ArgumentException("Le numéro de permis de conduire est obligatoire.");
        }
    }
}