using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using OpticaPro.Models;
using Supabase.Realtime;
using Supabase.Realtime.PostgresChanges;

namespace OpticaPro.Services
{
    public static class TransferService
    {
        // ==========================================
        // 1. LÓGICA PARA ENVIAR LA RECETA
        // ==========================================
        public static async Task<(bool IsSuccess, string ErrorMessage)> SendPrescriptionAsync(Patient patient, ClinicalExam exam, string currentLicenseKey, string myBranchName, string targetBranchName)
        {
            try
            {
                var client = SupabaseService.Client;

                var transfer = new PrescriptionTransferModel
                {
                    LicenseKey = currentLicenseKey,
                    FromBranch = myBranchName,
                    ToBranch = targetBranchName,
                    Status = "PENDIENTE",
                    CreatedAt = DateTime.UtcNow,

                    PatientName = patient.FullName ?? "Paciente Sin Nombre",
                    PatientDni = patient.Dni ?? "",
                    PatInitials = patient.Initials,
                    PatAge = patient.Age,
                    PatOccupation = patient.Occupation,
                    PatPhone = patient.Phone,
                    PatEmail = patient.Email,
                    PatAddress = patient.Address,
                    PatCity = patient.City,
                    PatLastVisit = patient.LastVisit,
                    PatStatus = patient.Status,
                    PatVisualHistory = patient.VisualHistory,

                    ExamDate = exam.Date,
                    ExamMotivoConsulta = exam.MotivoConsulta,
                    ExamHistoriaEnfermedad = exam.HistoriaEnfermedad,
                    ExamMedicacionActual = exam.MedicacionActual,

                    ExamLensoSphOd = exam.LensoSphOD,
                    ExamLensoCylOd = exam.LensoCylOD,
                    ExamLensoAxisOd = exam.LensoAxisOD,
                    ExamLensoAddOd = exam.LensoAddOD,
                    ExamLensoSphOi = exam.LensoSphOI,
                    ExamLensoCylOi = exam.LensoCylOI,
                    ExamLensoAxisOi = exam.LensoAxisOI,
                    ExamLensoAddOi = exam.LensoAddOI,
                    ExamLensoTipoLente = exam.LensoTipoLente,

                    ExamAntecedentesSistemicos = exam.AntecedentesSistemicos,
                    ExamAntecedentesOculares = exam.AntecedentesOculares,

                    ExamSphereOd = exam.SphereOD,
                    ExamCylOd = exam.CylOD,
                    ExamAxisOd = exam.AxisOD,
                    ExamAddOd = exam.AddOD,
                    ExamSphereOi = exam.SphereOI,
                    ExamCylOi = exam.CylOI,
                    ExamAxisOi = exam.AxisOI,
                    ExamAddOi = exam.AddOI,
                    ExamAvOd = exam.AvOD,
                    ExamAvOi = exam.AvOI,
                    ExamAvscOd = exam.AvscOD,
                    ExamAvscOi = exam.AvscOI,
                    ExamDip = exam.Dip,

                    ExamK1Od = exam.K1OD,
                    ExamK2Od = exam.K2OD,
                    ExamKaxisOd = exam.KAxisOD,
                    ExamK1Oi = exam.K1OI,
                    ExamK2Oi = exam.K2OI,
                    ExamKaxisOi = exam.KAxisOI,

                    ExamParpadosOd = exam.ParpadosOD,
                    ExamParpadosOi = exam.ParpadosOI,
                    ExamPterigionOd = exam.PterigionOD,
                    ExamPterigionOi = exam.PterigionOI,
                    ExamCorneaOd = exam.CorneaOD,
                    ExamCorneaOi = exam.CorneaOI,
                    ExamCatarataOd = exam.CatarataOD,
                    ExamCatarataOi = exam.CatarataOI,
                    ExamGlaucomaOd = exam.GlaucomaOD,
                    ExamGlaucomaOi = exam.GlaucomaOI,
                    ExamFondoExcavacion = exam.FondoExcavacion,
                    ExamFondoMacula = exam.FondoMacula,
                    ExamFondoRetina = exam.FondoRetina,

                    ExamMotilidadVersiones = exam.MotilidadVersiones,
                    ExamCoverTestLejos = exam.CoverTestLejos,
                    ExamCoverTestCerca = exam.CoverTestCerca,
                    ExamPpc = exam.PPC,
                    ExamMotilidadObs = exam.MotilidadObs,

                    ExamDiagnosticoResumen = exam.DiagnosticoResumen,
                    ExamPatologiaBinocular = exam.PatologiaBinocular,
                    ExamObservaciones = exam.Observaciones,
                    ExamSugerenciaDiseno = exam.SugerenciaDiseno,
                    ExamSugerenciaMaterial = exam.SugerenciaMaterial
                };

                await client.From<PrescriptionTransferModel>().Insert(transfer);
                return (true, string.Empty);
            }
            catch (Exception ex)
            {
                string errorMsg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return (false, errorMsg);
            }
        }

        // ==========================================
        // 2. LÓGICA DE DESCARGA (MANTENIDA POR SEGURIDAD)
        // ==========================================
        public static async Task<int> ReceiveAndProcessPrescriptionsAsync(string currentLicenseKey, string myBranchName)
        {
            int downloadedCount = 0;

            try
            {
                var client = SupabaseService.Client;

                var response = await client.From<PrescriptionTransferModel>()
                    .Where(x => x.LicenseKey == currentLicenseKey)
                    .Where(x => x.ToBranch == myBranchName)
                    .Where(x => x.Status == "PENDIENTE")
                    .Get();

                var pendingTransfers = response.Models;

                if (pendingTransfers == null || pendingTransfers.Count == 0)
                {
                    return 0;
                }

                foreach (var transfer in pendingTransfers)
                {
                    bool processSuccess = false;

                    try
                    {
                        string safeDni = string.IsNullOrWhiteSpace(transfer.PatientDni) ? $"SINDNI-{Guid.NewGuid().ToString().Substring(0, 6)}" : transfer.PatientDni;

                        Patient receivedPatient = new Patient
                        {
                            FullName = string.IsNullOrWhiteSpace(transfer.PatientName) ? "Paciente Sin Nombre" : transfer.PatientName,
                            Initials = transfer.PatInitials ?? "",
                            Dni = safeDni,
                            Age = transfer.PatAge ?? 0,
                            Occupation = transfer.PatOccupation ?? "",
                            Phone = transfer.PatPhone ?? "",
                            Email = transfer.PatEmail ?? "",
                            Address = transfer.PatAddress ?? "",
                            City = transfer.PatCity ?? "",
                            LastVisit = transfer.PatLastVisit ?? "",
                            Status = transfer.PatStatus ?? "",
                            VisualHistory = transfer.PatVisualHistory ?? ""
                        };

                        ClinicalExam receivedExam = new ClinicalExam
                        {
                            Date = string.IsNullOrWhiteSpace(transfer.ExamDate) ? DateTime.Now.ToString("dd/MM/yyyy") : transfer.ExamDate,
                            MotivoConsulta = transfer.ExamMotivoConsulta ?? "",
                            HistoriaEnfermedad = transfer.ExamHistoriaEnfermedad ?? "",
                            MedicacionActual = transfer.ExamMedicacionActual ?? "",

                            LensoSphOD = transfer.ExamLensoSphOd ?? "",
                            LensoCylOD = transfer.ExamLensoCylOd ?? "",
                            LensoAxisOD = transfer.ExamLensoAxisOd ?? "",
                            LensoAddOD = transfer.ExamLensoAddOd ?? "",
                            LensoSphOI = transfer.ExamLensoSphOi ?? "",
                            LensoCylOI = transfer.ExamLensoCylOi ?? "",
                            LensoAxisOI = transfer.ExamLensoAxisOi ?? "",
                            LensoAddOI = transfer.ExamLensoAddOi ?? "",
                            LensoTipoLente = transfer.ExamLensoTipoLente ?? "",

                            AntecedentesSistemicos = transfer.ExamAntecedentesSistemicos ?? "",
                            AntecedentesOculares = transfer.ExamAntecedentesOculares ?? "",

                            SphereOD = transfer.ExamSphereOd ?? "",
                            CylOD = transfer.ExamCylOd ?? "",
                            AxisOD = transfer.ExamAxisOd ?? "",
                            AddOD = transfer.ExamAddOd ?? "",
                            SphereOI = transfer.ExamSphereOi ?? "",
                            CylOI = transfer.ExamCylOi ?? "",
                            AxisOI = transfer.ExamAxisOi ?? "",
                            AddOI = transfer.ExamAddOi ?? "",
                            AvOD = transfer.ExamAvOd ?? "",
                            AvOI = transfer.ExamAvOi ?? "",
                            AvscOD = transfer.ExamAvscOd ?? "",
                            AvscOI = transfer.ExamAvscOi ?? "",
                            Dip = transfer.ExamDip ?? "",

                            K1OD = transfer.ExamK1Od ?? "",
                            K2OD = transfer.ExamK2Od ?? "",
                            KAxisOD = transfer.ExamKaxisOd ?? "",
                            K1OI = transfer.ExamK1Oi ?? "",
                            K2OI = transfer.ExamK2Oi ?? "",
                            KAxisOI = transfer.ExamKaxisOi ?? "",

                            ParpadosOD = transfer.ExamParpadosOd ?? "",
                            ParpadosOI = transfer.ExamParpadosOi ?? "",
                            PterigionOD = transfer.ExamPterigionOd ?? "",
                            PterigionOI = transfer.ExamPterigionOi ?? "",
                            CorneaOD = transfer.ExamCorneaOd ?? "",
                            CorneaOI = transfer.ExamCorneaOi ?? "",
                            CatarataOD = transfer.ExamCatarataOd ?? "",
                            CatarataOI = transfer.ExamCatarataOi ?? "",
                            GlaucomaOD = transfer.ExamGlaucomaOd ?? "",
                            GlaucomaOI = transfer.ExamGlaucomaOi ?? "",
                            FondoExcavacion = transfer.ExamFondoExcavacion ?? "",
                            FondoMacula = transfer.ExamFondoMacula ?? "",
                            FondoRetina = transfer.ExamFondoRetina ?? "",

                            MotilidadVersiones = transfer.ExamMotilidadVersiones ?? "",
                            CoverTestLejos = transfer.ExamCoverTestLejos ?? "",
                            CoverTestCerca = transfer.ExamCoverTestCerca ?? "",
                            PPC = transfer.ExamPpc ?? "",
                            MotilidadObs = transfer.ExamMotilidadObs ?? "",

                            DiagnosticoResumen = transfer.ExamDiagnosticoResumen ?? "",
                            PatologiaBinocular = transfer.ExamPatologiaBinocular ?? "",
                            Observaciones = transfer.ExamObservaciones ?? "",
                            SugerenciaDiseno = transfer.ExamSugerenciaDiseno ?? "",
                            SugerenciaMaterial = transfer.ExamSugerenciaMaterial ?? ""
                        };

                        // CONDICIÓN ESTRICTA PARA EVITAR MEZCLAR PACIENTES DISTINTOS
                        var allPatients = PatientRepository.GetAllPatients();
                        Patient existingPatient = null;

                        if (allPatients != null)
                        {
                            existingPatient = allPatients.FirstOrDefault(p =>
                                !string.IsNullOrWhiteSpace(p.Dni) && p.Dni == receivedPatient.Dni &&
                                !string.IsNullOrWhiteSpace(p.FullName) && p.FullName.Trim().ToLower() == receivedPatient.FullName.Trim().ToLower() &&
                                (p.Phone ?? "").Trim() == (receivedPatient.Phone ?? "").Trim()
                            );
                        }

                        string finalPatientId = "";

                        if (existingPatient == null)
                        {
                            receivedPatient.Id = Guid.NewGuid().ToString();
                            PatientRepository.AddPatient(receivedPatient);
                            finalPatientId = receivedPatient.Id;
                        }
                        else
                        {
                            finalPatientId = existingPatient.Id;
                        }

                        receivedExam.Id = 0;
                        receivedExam.PatientId = finalPatientId;

                        PatientRepository.SaveClinicalExam(receivedExam);

                        processSuccess = true;
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Error procesando paciente {transfer.PatientName}: {ex.Message}");
                    }

                    if (processSuccess)
                    {
                        await client.From<PrescriptionTransferModel>()
                                    .Where(x => x.Id == transfer.Id)
                                    .Delete();

                        downloadedCount++;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error conectando con Supabase: {ex.Message}");
            }

            return downloadedCount;
        }

        // ==========================================
        // 3. OBTENER RECETAS PENDIENTES SIN GUARDARLAS AÚN (NUEVO)
        // ==========================================
        public static async Task<List<PrescriptionTransferModel>> GetPendingTransfersAsync(string currentLicenseKey, string myBranchName)
        {
            try
            {
                var client = SupabaseService.Client;

                var response = await client.From<PrescriptionTransferModel>()
                    .Where(x => x.LicenseKey == currentLicenseKey)
                    .Where(x => x.ToBranch == myBranchName)
                    .Where(x => x.Status == "PENDIENTE")
                    .Get();

                return response.Models ?? new List<PrescriptionTransferModel>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error obteniendo transferencias pendientes: {ex.Message}");
                return new List<PrescriptionTransferModel>();
            }
        }

        // ==========================================
        // 4. VIGILANTE EN TIEMPO REAL
        // ==========================================
        public static async Task StartTransferWatchdog(string currentLicenseKey, string myBranchName, Action<PrescriptionTransferModel> onNewTransferReceived)
        {
            try
            {
                var client = SupabaseService.Client;

                var channel = await client.From<PrescriptionTransferModel>()
                    .On(PostgresChangesOptions.ListenType.Inserts, (sender, change) =>
                    {
                        var newTransfer = change.Model<PrescriptionTransferModel>();

                        if (newTransfer != null &&
                            newTransfer.LicenseKey == currentLicenseKey &&
                            newTransfer.ToBranch == myBranchName &&
                            newTransfer.Status == "PENDIENTE")
                        {
                            onNewTransferReceived?.Invoke(newTransfer);
                        }
                    });

                await channel.Subscribe();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error en vigilante de transferencias: {ex.Message}");
            }
        }

        // ==========================================
        // 5. MÉTODOS PARA GESTIÓN INDIVIDUAL (NUEVOS BOTONES)
        // ==========================================
        public static async Task<(bool IsSuccess, string PatientId)> ProcessSingleTransferAsync(PrescriptionTransferModel transfer)
        {
            try
            {
                var client = SupabaseService.Client;

                string safeDni = string.IsNullOrWhiteSpace(transfer.PatientDni) ? $"SINDNI-{Guid.NewGuid().ToString().Substring(0, 6)}" : transfer.PatientDni;

                Patient receivedPatient = new Patient
                {
                    FullName = string.IsNullOrWhiteSpace(transfer.PatientName) ? "Paciente Sin Nombre" : transfer.PatientName,
                    Initials = transfer.PatInitials ?? "",
                    Dni = safeDni,
                    Age = transfer.PatAge ?? 0,
                    Occupation = transfer.PatOccupation ?? "",
                    Phone = transfer.PatPhone ?? "",
                    Email = transfer.PatEmail ?? "",
                    Address = transfer.PatAddress ?? "",
                    City = transfer.PatCity ?? "",
                    LastVisit = transfer.PatLastVisit ?? "",
                    Status = transfer.PatStatus ?? "",
                    VisualHistory = transfer.PatVisualHistory ?? ""
                };

                ClinicalExam receivedExam = new ClinicalExam
                {
                    Date = string.IsNullOrWhiteSpace(transfer.ExamDate) ? DateTime.Now.ToString("dd/MM/yyyy") : transfer.ExamDate,
                    MotivoConsulta = transfer.ExamMotivoConsulta ?? "",
                    HistoriaEnfermedad = transfer.ExamHistoriaEnfermedad ?? "",
                    MedicacionActual = transfer.ExamMedicacionActual ?? "",

                    LensoSphOD = transfer.ExamLensoSphOd ?? "",
                    LensoCylOD = transfer.ExamLensoCylOd ?? "",
                    LensoAxisOD = transfer.ExamLensoAxisOd ?? "",
                    LensoAddOD = transfer.ExamLensoAddOd ?? "",
                    LensoSphOI = transfer.ExamLensoSphOi ?? "",
                    LensoCylOI = transfer.ExamLensoCylOi ?? "",
                    LensoAxisOI = transfer.ExamLensoAxisOi ?? "",
                    LensoAddOI = transfer.ExamLensoAddOi ?? "",
                    LensoTipoLente = transfer.ExamLensoTipoLente ?? "",

                    AntecedentesSistemicos = transfer.ExamAntecedentesSistemicos ?? "",
                    AntecedentesOculares = transfer.ExamAntecedentesOculares ?? "",

                    SphereOD = transfer.ExamSphereOd ?? "",
                    CylOD = transfer.ExamCylOd ?? "",
                    AxisOD = transfer.ExamAxisOd ?? "",
                    AddOD = transfer.ExamAddOd ?? "",
                    SphereOI = transfer.ExamSphereOi ?? "",
                    CylOI = transfer.ExamCylOi ?? "",
                    AxisOI = transfer.ExamAxisOi ?? "",
                    AddOI = transfer.ExamAddOi ?? "",
                    AvOD = transfer.ExamAvOd ?? "",
                    AvOI = transfer.ExamAvOi ?? "",
                    AvscOD = transfer.ExamAvscOd ?? "",
                    AvscOI = transfer.ExamAvscOi ?? "",
                    Dip = transfer.ExamDip ?? "",

                    K1OD = transfer.ExamK1Od ?? "",
                    K2OD = transfer.ExamK2Od ?? "",
                    KAxisOD = transfer.ExamKaxisOd ?? "",
                    K1OI = transfer.ExamK1Oi ?? "",
                    K2OI = transfer.ExamK2Oi ?? "",
                    KAxisOI = transfer.ExamKaxisOi ?? "",

                    ParpadosOD = transfer.ExamParpadosOd ?? "",
                    ParpadosOI = transfer.ExamParpadosOi ?? "",
                    PterigionOD = transfer.ExamPterigionOd ?? "",
                    PterigionOI = transfer.ExamPterigionOi ?? "",
                    CorneaOD = transfer.ExamCorneaOd ?? "",
                    CorneaOI = transfer.ExamCorneaOi ?? "",
                    CatarataOD = transfer.ExamCatarataOd ?? "",
                    CatarataOI = transfer.ExamCatarataOi ?? "",
                    GlaucomaOD = transfer.ExamGlaucomaOd ?? "",
                    GlaucomaOI = transfer.ExamGlaucomaOi ?? "",
                    FondoExcavacion = transfer.ExamFondoExcavacion ?? "",
                    FondoMacula = transfer.ExamFondoMacula ?? "",
                    FondoRetina = transfer.ExamFondoRetina ?? "",

                    MotilidadVersiones = transfer.ExamMotilidadVersiones ?? "",
                    CoverTestLejos = transfer.ExamCoverTestLejos ?? "",
                    CoverTestCerca = transfer.ExamCoverTestCerca ?? "",
                    PPC = transfer.ExamPpc ?? "",
                    MotilidadObs = transfer.ExamMotilidadObs ?? "",

                    DiagnosticoResumen = transfer.ExamDiagnosticoResumen ?? "",
                    PatologiaBinocular = transfer.ExamPatologiaBinocular ?? "",
                    Observaciones = transfer.ExamObservaciones ?? "",
                    SugerenciaDiseno = transfer.ExamSugerenciaDiseno ?? "",
                    SugerenciaMaterial = transfer.ExamSugerenciaMaterial ?? ""
                };

                // CONDICIÓN ESTRICTA DE MATCHING (NOMBRE + DNI + TELÉFONO)
                var allPatients = PatientRepository.GetAllPatients();
                Patient existingPatient = null;

                if (allPatients != null)
                {
                    existingPatient = allPatients.FirstOrDefault(p =>
                        !string.IsNullOrWhiteSpace(p.Dni) && p.Dni == receivedPatient.Dni &&
                        !string.IsNullOrWhiteSpace(p.FullName) && p.FullName.Trim().ToLower() == receivedPatient.FullName.Trim().ToLower() &&
                        (p.Phone ?? "").Trim() == (receivedPatient.Phone ?? "").Trim()
                    );
                }

                string finalPatientId = "";

                if (existingPatient == null)
                {
                    receivedPatient.Id = Guid.NewGuid().ToString();
                    PatientRepository.AddPatient(receivedPatient);
                    finalPatientId = receivedPatient.Id;
                }
                else
                {
                    finalPatientId = existingPatient.Id;
                }

                receivedExam.Id = 0;
                receivedExam.PatientId = finalPatientId;
                PatientRepository.SaveClinicalExam(receivedExam);

                // Borramos de Supabase porque ya fue procesada
                await client.From<PrescriptionTransferModel>().Where(x => x.Id == transfer.Id).Delete();

                return (true, finalPatientId);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error procesando una receta: {ex.Message}");
                return (false, string.Empty);
            }
        }
    }
}