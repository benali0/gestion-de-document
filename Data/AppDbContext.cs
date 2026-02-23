using gestion_de_document.Models;
using Microsoft.EntityFrameworkCore;

namespace gestion_de_document.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<DocumentType> DocumentTypes => Set<DocumentType>();
    public DbSet<DocumentRequest> DocumentRequests => Set<DocumentRequest>();
    public DbSet<Departement> Departements => Set<Departement>();
    public DbSet<AcademicYear> AcademicYears => Set<AcademicYear>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<DocumentRequest>()
            .HasOne(r => r.User)
            .WithMany(u => u.DocumentRequests)
            .HasForeignKey(r => r.UserId);

        modelBuilder.Entity<DocumentRequest>()
            .HasOne(r => r.DocumentType)
            .WithMany(dt => dt.DocumentRequests)
            .HasForeignKey(r => r.DocumentTypeId);

        modelBuilder.Entity<User>()
            .HasOne(u => u.Departement)
            .WithMany(d => d.Users)
            .HasForeignKey(u => u.DepartementId);

        // Seed départements
        modelBuilder.Entity<Departement>().HasData(
            new Departement { Id = 1, Name = "Informatique" },
            new Departement { Id = 2, Name = "Mathématiques" },
            new Departement { Id = 3, Name = "Physique" },
            new Departement { Id = 4, Name = "Chimie" },
            new Departement { Id = 5, Name = "Biologie" },
            new Departement { Id = 6, Name = "Lettres" },
            new Departement { Id = 7, Name = "Droit" },
            new Departement { Id = 8, Name = "Économie" }
        );

        // Seed document types for students
        modelBuilder.Entity<DocumentType>().HasData(
            new DocumentType { Id = 1, Name = "Attestation d'inscription", ForRole = UserRole.Student },
            new DocumentType { Id = 2, Name = "Attestation de présence", ForRole = UserRole.Student },
            new DocumentType { Id = 3, Name = "Attestation de réussite", ForRole = UserRole.Student },
            new DocumentType { Id = 4, Name = "Attestation de scolarité", ForRole = UserRole.Student },
            new DocumentType { Id = 5, Name = "Relevé de notes", ForRole = UserRole.Student },
            new DocumentType { Id = 6, Name = "Certificat de bonne conduite", ForRole = UserRole.Student },
            new DocumentType { Id = 7, Name = "Attestation de stage", ForRole = UserRole.Student },
            new DocumentType { Id = 8, Name = "Convention de stage", ForRole = UserRole.Student },
            new DocumentType { Id = 9, Name = "Attestation de non-inscription", ForRole = UserRole.Student },
            new DocumentType { Id = 10, Name = "Attestation d'assiduité", ForRole = UserRole.Student },
            new DocumentType { Id = 11, Name = "Attestation de classement", ForRole = UserRole.Student },
            new DocumentType { Id = 12, Name = "Diplôme provisoire", ForRole = UserRole.Student },
            new DocumentType { Id = 13, Name = "Copie conforme du diplôme", ForRole = UserRole.Student },
            new DocumentType { Id = 14, Name = "Attestation de situation académique", ForRole = UserRole.Student },
            new DocumentType { Id = 15, Name = "Autorisation de soutenance", ForRole = UserRole.Student },
            // Teacher documents
            new DocumentType { Id = 16, Name = "Attestation de travail", ForRole = UserRole.Teacher },
            new DocumentType { Id = 17, Name = "Attestation de salaire", ForRole = UserRole.Teacher },
            new DocumentType { Id = 18, Name = "Attestation d'exercice", ForRole = UserRole.Teacher },
            new DocumentType { Id = 19, Name = "Attestation de congé", ForRole = UserRole.Teacher },
            new DocumentType { Id = 20, Name = "Attestation de service fait", ForRole = UserRole.Teacher },
            new DocumentType { Id = 21, Name = "Attestation de charge horaire", ForRole = UserRole.Teacher },
            new DocumentType { Id = 22, Name = "Attestation d'encadrement", ForRole = UserRole.Teacher },
            new DocumentType { Id = 23, Name = "Décision de nomination", ForRole = UserRole.Teacher },
            new DocumentType { Id = 24, Name = "Attestation de titularisation", ForRole = UserRole.Teacher },
            new DocumentType { Id = 25, Name = "Attestation d'ancienneté", ForRole = UserRole.Teacher },
            new DocumentType { Id = 26, Name = "Autorisation de mission", ForRole = UserRole.Teacher },
            new DocumentType { Id = 27, Name = "Ordre de mission", ForRole = UserRole.Teacher },
            new DocumentType { Id = 28, Name = "Attestation pour banque", ForRole = UserRole.Teacher },
            new DocumentType { Id = 29, Name = "Fiche de paie", ForRole = UserRole.Teacher }
        );

        // Seed academic year
        modelBuilder.Entity<AcademicYear>().HasData(
            new AcademicYear { Id = 1, Label = "2024-2025", StartDate = new DateTime(2024, 9, 1), EndDate = new DateTime(2025, 7, 31), IsCurrent = true }
        );

        // Seed admin user (password: Admin@123)
        modelBuilder.Entity<User>().HasData(
            new User
            {
                Id = 1,
                Nom = "Admin",
                Prenom = "System",
                Email = "admin@university.com",
                Role = UserRole.Admin,
                PasswordHash = BCryptHelper.HashPassword("Admin@123")
            }
        );
    }
}
