using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using HealthCare.Models;

namespace HealthCare.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<DoctorProfile> DoctorProfiles { get; set; }
        public DbSet<PatientProfile> PatientProfiles { get; set; }
        public DbSet<Clinic> Clinics { get; set; }
        public DbSet<Specialty> Specialties { get; set; }
        public DbSet<DoctorSpecialty> DoctorSpecialties { get; set; }
        public DbSet<Appointment> Appointments { get; set; }
        public DbSet<Consultation> Consultations { get; set; }
        public DbSet<MedicalHistory> MedicalHistories { get; set; }
        public DbSet<Schedule> Schedules { get; set; }
        public DbSet<Feedback> Feedbacks { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Waitlist> Waitlists { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure ApplicationUser to DoctorProfile (One-to-One)
            modelBuilder.Entity<ApplicationUser>()
                .HasOne(au => au.DoctorProfile)
                .WithOne(dp => dp.User)
                .HasForeignKey<DoctorProfile>(dp => dp.DoctorID)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure ApplicationUser to PatientProfile (One-to-One)
            modelBuilder.Entity<ApplicationUser>()
                .HasOne(au => au.PatientProfile)
                .WithOne(pp => pp.User)
                .HasForeignKey<PatientProfile>(pp => pp.PatientID)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure DoctorSpecialty (Many-to-Many Join Table)
            modelBuilder.Entity<DoctorSpecialty>()
                .HasKey(ds => ds.DoctorSpecialtyID); // Use the explicit PK

            modelBuilder.Entity<DoctorSpecialty>()
                .HasOne(ds => ds.Doctor)
                .WithMany(d => d.DoctorSpecialties)
                .HasForeignKey(ds => ds.DoctorID)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<DoctorSpecialty>()
                .HasOne(ds => ds.Specialty)
                .WithMany(s => s.DoctorSpecialties)
                .HasForeignKey(ds => ds.SpecialtyID)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure Appointment
            modelBuilder.Entity<Appointment>()
                .HasOne(a => a.Doctor)
                .WithMany(d => d.Appointments)
                .HasForeignKey(a => a.DoctorID)
                .OnDelete(DeleteBehavior.Restrict); // Use Restrict to avoid cycles

            modelBuilder.Entity<Appointment>()
                .HasOne(a => a.Patient)
                .WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PatientID)
                .OnDelete(DeleteBehavior.Restrict); // Use Restrict to avoid cycles

            modelBuilder.Entity<Appointment>()
                .HasOne(a => a.Clinic)
                .WithMany(c => c.Appointments)
                .HasForeignKey(a => a.ClinicID)
                .OnDelete(DeleteBehavior.Restrict); // Use Restrict

            // Configure Consultation (One-to-One with Appointment)
            modelBuilder.Entity<Consultation>()
                .HasOne(c => c.Appointment)
                .WithOne(a => a.Consultation) // Corrected to One-to-One
                .HasForeignKey<Consultation>(c => c.AppointmentID)
                .OnDelete(DeleteBehavior.Cascade); // Deleting Appointment deletes Consultation

            // Configure Payment (One-to-One with Appointment)
            modelBuilder.Entity<Payment>()
                .HasOne(p => p.Appointment)
                .WithOne(a => a.Payment) // Corrected to One-to-One
                .HasForeignKey<Payment>(p => p.AppointmentID)
                .OnDelete(DeleteBehavior.Cascade); // Deleting Appointment deletes Payment

            // Configure Feedback
            modelBuilder.Entity<Feedback>()
                .HasOne(f => f.Appointment)
                .WithMany(a => a.Feedbacks)
                .HasForeignKey(f => f.AppointmentID)
                .OnDelete(DeleteBehavior.SetNull); // Allow deleting appointment but keeping feedback

            modelBuilder.Entity<Feedback>()
                .HasOne(f => f.Doctor)
                .WithMany(d => d.Feedbacks)
                .HasForeignKey(f => f.DoctorID)
                .OnDelete(DeleteBehavior.Restrict); // Don't delete doctor if feedback exists

            modelBuilder.Entity<Feedback>()
                .HasOne(f => f.Patient)
                .WithMany(p => p.Feedbacks)
                .HasForeignKey(f => f.PatientID)
                .OnDelete(DeleteBehavior.Restrict); // Don't delete patient if feedback exists

            // Configure MedicalHistory (One-to-Many with Patient)
            modelBuilder.Entity<MedicalHistory>()
                .HasOne(mh => mh.Patient)
                .WithMany(p => p.MedicalHistories)
                .HasForeignKey(mh => mh.PatientID)
                .OnDelete(DeleteBehavior.Cascade); // Deleting Patient deletes their history

            // Configure Schedule
            modelBuilder.Entity<Schedule>()
                .HasOne(s => s.Doctor)
                .WithMany(d => d.Schedules)
                .HasForeignKey(s => s.DoctorID)
                .OnDelete(DeleteBehavior.Cascade); // Deleting Doctor deletes their schedule

            modelBuilder.Entity<Schedule>()
                .HasOne(s => s.Clinic)
                .WithMany(c => c.Schedules)
                .HasForeignKey(s => s.ClinicID)
                .OnDelete(DeleteBehavior.Cascade); // Deleting Clinic deletes its schedules

            // Configure Waitlist
            modelBuilder.Entity<Waitlist>()
                .HasOne(w => w.Doctor)
                .WithMany(d => d.WaitlistEntries)
                .HasForeignKey(w => w.DoctorID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Waitlist>()
                .HasOne(w => w.Patient)
                .WithMany(p => p.WaitlistEntries)
                .HasForeignKey(w => w.PatientID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Waitlist>()
                .HasOne(w => w.Clinic)
                .WithMany(c => c.WaitlistEntries)
                .HasForeignKey(w => w.ClinicID)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}