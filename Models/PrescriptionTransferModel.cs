using System;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace OpticaPro.Models
{
    [Table("prescription_transfers")]
    public class PrescriptionTransferModel : BaseModel
    {
        [PrimaryKey("id", false)]
        public string Id { get; set; }

        [Column("license_key")]
        public string LicenseKey { get; set; }

        [Column("from_branch")]
        public string FromBranch { get; set; }

        [Column("to_branch")]
        public string ToBranch { get; set; }

        [Column("status")]
        public string Status { get; set; }

        [Column("created_at")]
        public DateTime CreatedAt { get; set; }

        // ==========================================
        // DATOS DEL PACIENTE
        // ==========================================
        [Column("pat_full_name")] public string PatientName { get; set; }
        [Column("pat_initials")] public string PatInitials { get; set; }
        [Column("pat_dni")] public string PatientDni { get; set; }
        [Column("pat_age")] public int? PatAge { get; set; }
        [Column("pat_occupation")] public string PatOccupation { get; set; }
        [Column("pat_phone")] public string PatPhone { get; set; }
        [Column("pat_email")] public string PatEmail { get; set; }
        [Column("pat_address")] public string PatAddress { get; set; }
        [Column("pat_city")] public string PatCity { get; set; }
        [Column("pat_last_visit")] public string PatLastVisit { get; set; }
        [Column("pat_status")] public string PatStatus { get; set; }
        [Column("pat_visual_history")] public string PatVisualHistory { get; set; }

        // ==========================================
        // DATOS DEL EXAMEN (ANAMNESIS)
        // ==========================================
        [Column("exam_date")] public string ExamDate { get; set; }
        [Column("exam_motivo_consulta")] public string ExamMotivoConsulta { get; set; }
        [Column("exam_historia_enfermedad")] public string ExamHistoriaEnfermedad { get; set; }
        [Column("exam_medicacion_actual")] public string ExamMedicacionActual { get; set; }

        // ==========================================
        // DATOS DEL EXAMEN (LENSOMETRÍA)
        // ==========================================
        [Column("exam_lenso_sph_od")] public string ExamLensoSphOd { get; set; }
        [Column("exam_lenso_cyl_od")] public string ExamLensoCylOd { get; set; }
        [Column("exam_lenso_axis_od")] public string ExamLensoAxisOd { get; set; }
        [Column("exam_lenso_add_od")] public string ExamLensoAddOd { get; set; }
        [Column("exam_lenso_sph_oi")] public string ExamLensoSphOi { get; set; }
        [Column("exam_lenso_cyl_oi")] public string ExamLensoCylOi { get; set; }
        [Column("exam_lenso_axis_oi")] public string ExamLensoAxisOi { get; set; }
        [Column("exam_lenso_add_oi")] public string ExamLensoAddOi { get; set; }
        [Column("exam_lenso_tipo_lente")] public string ExamLensoTipoLente { get; set; }

        // ==========================================
        // DATOS DEL EXAMEN (ANTECEDENTES)
        // ==========================================
        [Column("exam_antecedentes_sistemicos")] public string ExamAntecedentesSistemicos { get; set; }
        [Column("exam_antecedentes_oculares")] public string ExamAntecedentesOculares { get; set; }

        // ==========================================
        // DATOS DEL EXAMEN (REFRACCIÓN)
        // ==========================================
        [Column("exam_sphere_od")] public string ExamSphereOd { get; set; }
        [Column("exam_cyl_od")] public string ExamCylOd { get; set; }
        [Column("exam_axis_od")] public string ExamAxisOd { get; set; }
        [Column("exam_add_od")] public string ExamAddOd { get; set; }
        [Column("exam_sphere_oi")] public string ExamSphereOi { get; set; }
        [Column("exam_cyl_oi")] public string ExamCylOi { get; set; }
        [Column("exam_axis_oi")] public string ExamAxisOi { get; set; }
        [Column("exam_add_oi")] public string ExamAddOi { get; set; }
        [Column("exam_av_od")] public string ExamAvOd { get; set; }
        [Column("exam_av_oi")] public string ExamAvOi { get; set; }
        [Column("exam_avsc_od")] public string ExamAvscOd { get; set; }
        [Column("exam_avsc_oi")] public string ExamAvscOi { get; set; }
        [Column("exam_dip")] public string ExamDip { get; set; }

        // ==========================================
        // DATOS DEL EXAMEN (QUERATOMETRÍA)
        // ==========================================
        [Column("exam_k1_od")] public string ExamK1Od { get; set; }
        [Column("exam_k2_od")] public string ExamK2Od { get; set; }
        [Column("exam_kaxis_od")] public string ExamKaxisOd { get; set; }
        [Column("exam_k1_oi")] public string ExamK1Oi { get; set; }
        [Column("exam_k2_oi")] public string ExamK2Oi { get; set; }
        [Column("exam_kaxis_oi")] public string ExamKaxisOi { get; set; }

        // ==========================================
        // DATOS DEL EXAMEN (SALUD OCULAR)
        // ==========================================
        [Column("exam_parpados_od")] public string ExamParpadosOd { get; set; }
        [Column("exam_parpados_oi")] public string ExamParpadosOi { get; set; }
        [Column("exam_pterigion_od")] public string ExamPterigionOd { get; set; }
        [Column("exam_pterigion_oi")] public string ExamPterigionOi { get; set; }
        [Column("exam_cornea_od")] public string ExamCorneaOd { get; set; }
        [Column("exam_cornea_oi")] public string ExamCorneaOi { get; set; }
        [Column("exam_catarata_od")] public string ExamCatarataOd { get; set; }
        [Column("exam_catarata_oi")] public string ExamCatarataOi { get; set; }
        [Column("exam_glaucoma_od")] public string ExamGlaucomaOd { get; set; }
        [Column("exam_glaucoma_oi")] public string ExamGlaucomaOi { get; set; }
        [Column("exam_fondo_excavacion")] public string ExamFondoExcavacion { get; set; }
        [Column("exam_fondo_macula")] public string ExamFondoMacula { get; set; }
        [Column("exam_fondo_retina")] public string ExamFondoRetina { get; set; }

        // ==========================================
        // DATOS DEL EXAMEN (MOTILIDAD OCULAR)
        // ==========================================
        [Column("exam_motilidad_versiones")] public string ExamMotilidadVersiones { get; set; }
        [Column("exam_cover_test_lejos")] public string ExamCoverTestLejos { get; set; }
        [Column("exam_cover_test_cerca")] public string ExamCoverTestCerca { get; set; }
        [Column("exam_ppc")] public string ExamPpc { get; set; }
        [Column("exam_motilidad_obs")] public string ExamMotilidadObs { get; set; }

        // ==========================================
        // DATOS DEL EXAMEN (DIAGNÓSTICO Y PLAN)
        // ==========================================
        [Column("exam_diagnostico_resumen")] public string ExamDiagnosticoResumen { get; set; }
        [Column("exam_patologia_binocular")] public string ExamPatologiaBinocular { get; set; }
        [Column("exam_observaciones")] public string ExamObservaciones { get; set; }
        [Column("exam_sugerencia_diseno")] public string ExamSugerenciaDiseno { get; set; }
        [Column("exam_sugerencia_material")] public string ExamSugerenciaMaterial { get; set; }
    }
}