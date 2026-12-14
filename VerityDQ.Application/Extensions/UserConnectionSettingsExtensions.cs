using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Text;
using VerityDQ.Application.Models;

namespace VerityDQ.Application.Extensions
{
    public static class UserConnectionSettingsExtensions
    {
        public static string BuildPrimaryConnectionString(
            this UserConnectionSettings settings)
        {
            if (string.IsNullOrWhiteSpace(settings.Server) ||
                string.IsNullOrWhiteSpace(settings.Database))
            {
                throw new InvalidOperationException(
                    "SQL Server and database are required.");
            }

            return Build(
                settings.Server,
                settings.Database,
                settings.TrustServerCertificate,
                settings.AuthenticationType,
                settings.UserName,
                settings.Password,
                "SQL Server username and password are required.");
        }

        public static string BuildReferenceConnectionString(
            this UserConnectionSettings settings)
        {
            if (string.IsNullOrWhiteSpace(settings.ReferenceServer) ||
                string.IsNullOrWhiteSpace(settings.ReferenceDatabase))
            {
                throw new InvalidOperationException(
                    "Reference SQL Server and database are required. Please configure them in Settings.");
            }

            return Build(
                settings.ReferenceServer,
                settings.ReferenceDatabase,
                settings.ReferenceTrustServerCertificate,
                settings.ReferenceAuthenticationType,
                settings.ReferenceUserName,
                settings.ReferencePassword,
                "Reference database username and password are required.");
        }

        private static string Build(
            string server,
            string database,
            bool trustServerCertificate,
            string? authenticationType,
            string? userName,
            string? password,
            string missingCredentialsMessage)
        {
            var builder = new SqlConnectionStringBuilder
            {
                DataSource = server,
                InitialCatalog = database,
                TrustServerCertificate = trustServerCertificate,
                Encrypt = true,
                ConnectTimeout = 15
            };

            if (authenticationType == "Windows")
            {
                builder.IntegratedSecurity = true;
            }
            else
            {
                if (string.IsNullOrWhiteSpace(userName) ||
                    string.IsNullOrWhiteSpace(password))
                {
                    throw new InvalidOperationException(missingCredentialsMessage);
                }

                builder.UserID = userName;
                builder.Password = password;
            }

            return builder.ConnectionString;
        }
    }
}
