using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using HealthCare.Data;
using HealthCare.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace HealthCare.Data
{
    public static class DbInitializer
    {
        public static async Task InitializeAsync(ApplicationDbContext context, UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            try
            {
                // Ensure the database is created and migrations are applied
                await context.Database.MigrateAsync();

                // --- 1. SEED ROLES ---
                string[] roleNames = { "Admin", "Doctor", "Patient" };
                foreach (var roleName in roleNames)
                {
                    if (!await roleManager.RoleExistsAsync(roleName))
                    {
                        await roleManager.CreateAsync(new IdentityRole(roleName));
                    }
                }

                // --- 2. SEED USERS (Admin, Doctor, Patient) ---
                ApplicationUser adminUser = null;
                ApplicationUser doctorUser = null;
                ApplicationUser patientUser = null;

                // Seed Admin
                if (!await userManager.Users.AnyAsync(u => u.Email == "admin@healthcare.com"))
                {
                    adminUser = new ApplicationUser { UserName = "admin@healthcare.com", Email = "admin@healthcare.com", EmailConfirmed = true };
                    var result = await userManager.CreateAsync(adminUser, "Admin@123");
                    if (!result.Succeeded) throw new Exception($"Failed to create admin user: {string.Join(", ", result.Errors.Select(e => e.Description))}");
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
                else
                {
                    adminUser = await userManager.FindByEmailAsync("admin@healthcare.com");
                }


                // Seed Doctor & Profile
                if (!await userManager.Users.AnyAsync(u => u.Email == "doctor@healthcare.com"))
                {
                    doctorUser = new ApplicationUser { UserName = "doctor@healthcare.com", Email = "doctor@healthcare.com", EmailConfirmed = true };
                    var result = await userManager.CreateAsync(doctorUser, "Doctor@123");
                    if (!result.Succeeded) throw new Exception($"Failed to create doctor user: {string.Join(", ", result.Errors.Select(e => e.Description))}");
                    await userManager.AddToRoleAsync(doctorUser, "Doctor");

                    var doctorProfile = new DoctorProfile
                    {
                        DoctorID = doctorUser.Id,
                        FirstName = "John",
                        LastName = "Doe",
                        LicenseNumber = "LIC123",
                        Bio = "Experienced cardiologist",
                        ConsultationFee = 100.00m,
                        UpdatedAt = DateTime.UtcNow
                    };
                    context.DoctorProfiles.Add(doctorProfile);
                    await context.SaveChangesAsync(); // Save profile before seeding related data
                }
                else
                {
                    doctorUser = await userManager.FindByEmailAsync("doctor@healthcare.com");
                }


                // Seed Patient & Profile
                if (!await userManager.Users.AnyAsync(u => u.Email == "patient@healthcare.com"))
                {
                    patientUser = new ApplicationUser { UserName = "patient@healthcare.com", Email = "patient@healthcare.com", EmailConfirmed = true };
                    var result = await userManager.CreateAsync(patientUser, "Patient@123");
                    if (!result.Succeeded) throw new Exception($"Failed to create patient user: {string.Join(", ", result.Errors.Select(e => e.Description))}");
                    await userManager.AddToRoleAsync(patientUser, "Patient");

                    var patientProfile = new PatientProfile
                    {
                        PatientID = patientUser.Id,
                        FirstName = "Jane",
                        LastName = "Smith",
                        DateOfBirth = DateOnly.FromDateTime(DateTime.Now.AddYears(-30)),
                        Gender = "Female",
                        Address = "123 Main St",
                        PhoneNumber = "1234567890",
                        UpdatedAt = DateTime.UtcNow
                    };
                    context.PatientProfiles.Add(patientProfile);
                    await context.SaveChangesAsync(); // Save profile before seeding related data
                }
                else
                {
                    patientUser = await userManager.FindByEmailAsync("patient@healthcare.com");
                }

                // Ensure users are not null if they already existed
                doctorUser ??= await userManager.FindByEmailAsync("doctor@healthcare.com");
                patientUser ??= await userManager.FindByEmailAsync("patient@healthcare.com");


                // --- 3. SEED CLINIC ---
                Clinic clinic = null;
                if (!await context.Clinics.AnyAsync())
                {
                    clinic = new Clinic
                    {
                        Name = "Main Clinic",
                        Address = "456 Health Ave",
                        PhoneNumber = "9876543210",
                        OperatingHours = "Mon-Fri 9:00-17:00"
                    };
                    context.Clinics.Add(clinic);
                    await context.SaveChangesAsync();
                }
                else
                {
                    clinic = await context.Clinics.FirstAsync(); // Get the first existing clinic
                }

                // --- 4. SEED SPECIALTY ---
                Specialty specialty = null;
                if (!await context.Specialties.AnyAsync())
                {
                    specialty = new Specialty
                    {
                        Name = "Cardiology",
                        Description = "Heart and cardiovascular care"
                    };
                    context.Specialties.Add(specialty);
                    await context.SaveChangesAsync();
                }
                else
                {
                    specialty = await context.Specialties.FirstAsync(); // Get the first existing specialty
                }


                // --- 5. SEED DOCTOR SPECIALTY ---
                if (!await context.DoctorSpecialties.AnyAsync() && doctorUser != null && specialty != null)
                {
                    context.DoctorSpecialties.Add(new DoctorSpecialty
                    {
                        DoctorID = doctorUser.Id,
                        SpecialtyID = specialty.SpecialtyID
                    });
                    await context.SaveChangesAsync();
                }

                // --- 6. SEED SCHEDULE ---
                if (!await context.Schedules.AnyAsync() && doctorUser != null && clinic != null)
                {
                    context.Schedules.Add(new Schedule
                    {
                        DoctorID = doctorUser.Id,
                        ClinicID = clinic.ClinicID,
                        ScheduleDate = DateOnly.FromDateTime(DateTime.Today.AddDays(7)), // Next week
                        StartTime = new TimeSpan(9, 0, 0), // 9:00 AM
                        EndTime = new TimeSpan(12, 0, 0) // 12:00 PM
                    });
                    await context.SaveChangesAsync();
                }


                // --- 7. SEED APPOINTMENT ---
                Appointment appointment = null;
                if (!await context.Appointments.AnyAsync() && patientUser != null && doctorUser != null && clinic != null)
                {
                    appointment = new Appointment
                    {
                        PatientID = patientUser.Id,
                        DoctorID = doctorUser.Id,
                        ClinicID = clinic.ClinicID,
                        AppointmentDate = DateOnly.FromDateTime(DateTime.Today.AddDays(3)), // 3 days from now
                        StartTime = new TimeSpan(10, 0, 0), // 10:00 AM
                        EndTime = new TimeSpan(10, 30, 0), // 10:30 AM
                        ReasonForVisit = "Annual Checkup",
                        Status = AppointmentStatus.Confirmed // Example confirmed status
                    };
                    context.Appointments.Add(appointment);
                    await context.SaveChangesAsync();
                }
                else if (await context.Appointments.AnyAsync()) // If appointments exist, grab one for related seeds
                {
                    appointment = await context.Appointments.FirstAsync();
                }

                // --- 8. SEED CONSULTATION ---
                // Seed only if an appointment exists and no consultation for it yet
                if (!await context.Consultations.AnyAsync() && appointment != null)
                {
                    // Check if a consultation already exists for THIS specific appointment
                    bool consultationExistsForAppointment = await context.Consultations
                        .AnyAsync(c => c.AppointmentID == appointment.AppointmentID);

                    if (!consultationExistsForAppointment)
                    {
                        context.Consultations.Add(new Consultation
                        {
                            AppointmentID = appointment.AppointmentID,
                            Notes = "Patient is in good health. Advised on diet.",
                            Prescription = "None needed."
                        });
                        // Mark appointment as Completed if adding consultation notes
                        appointment.Status = AppointmentStatus.Completed;
                        context.Update(appointment);
                        await context.SaveChangesAsync();
                    }
                }


                // --- 9. SEED PAYMENT ---
                // Seed only if an appointment exists and no payment for it yet
                if (!await context.Payments.AnyAsync() && appointment != null)
                {
                    // Check if a payment already exists for THIS specific appointment
                    bool paymentExistsForAppointment = await context.Payments
                       .AnyAsync(p => p.AppointmentID == appointment.AppointmentID);

                    if (!paymentExistsForAppointment)
                    {
                        var doctorProfile = await context.DoctorProfiles.FindAsync(appointment.DoctorID);
                        context.Payments.Add(new Payment
                        {
                            AppointmentID = appointment.AppointmentID,
                            Amount = doctorProfile?.ConsultationFee ?? 50.00m, // Use doctor's fee or default
                            Status = PaymentStatus.Completed, // Example completed
                            PaymentMethod = "Credit Card",
                            TransactionId = "CONF-SEED123"
                        });
                        await context.SaveChangesAsync();
                    }
                }


                // --- 10. SEED MEDICAL HISTORY ---
                if (!await context.MedicalHistories.AnyAsync() && patientUser != null)
                {
                    context.MedicalHistories.Add(new MedicalHistory
                    {
                        PatientID = patientUser.Id,
                        Condition = "Seasonal Allergies",
                        DiagnosisDate = DateOnly.FromDateTime(DateTime.Now.AddYears(-2)),
                        Treatment = "Antihistamines as needed",
                        BloodType = "O+",
                        KnownAllergies = "Pollen"
                    });
                    await context.SaveChangesAsync();
                }


                // --- 11. SEED WAITLIST ---
                if (!await context.Waitlists.AnyAsync() && patientUser != null && doctorUser != null && clinic != null)
                {
                    context.Waitlists.Add(new Waitlist
                    {
                        PatientID = patientUser.Id,
                        DoctorID = doctorUser.Id,
                        ClinicID = clinic.ClinicID,
                        DesiredDate = DateOnly.FromDateTime(DateTime.Today.AddDays(10)),
                        PreferredStartTime = new TimeSpan(14, 0, 0), // 2:00 PM
                        ReasonForVisit = "Follow-up",
                        Status = WaitlistStatus.Pending
                    });
                    await context.SaveChangesAsync();
                }


                // --- 12. SEED FEEDBACK ---
                if (!await context.Feedbacks.AnyAsync() && patientUser != null && doctorUser != null && appointment != null)
                {
                    // Check if feedback already exists for THIS specific appointment/doctor/patient combo
                    bool feedbackExists = await context.Feedbacks
                      .AnyAsync(f => f.AppointmentID == appointment.AppointmentID && f.DoctorID == doctorUser.Id && f.PatientID == patientUser.Id);

                    if (!feedbackExists)
                    {
                        context.Feedbacks.Add(new Feedback
                        {
                            AppointmentID = appointment.AppointmentID, // Link feedback to an appointment
                            PatientID = patientUser.Id,
                            DoctorID = doctorUser.Id,
                            Rating = 5,
                            Message = "Dr. Doe was very helpful and informative."
                        });
                        await context.SaveChangesAsync();
                    }
                }

            }
            catch (Exception ex)
            {
                // Log the error (consider using a proper logging framework)
                Console.WriteLine($"Error seeding database: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
                }
                // Optional: Rethrow if you want the application startup to fail
                // throw;
            }
        }
    }
}