using SQLite;

namespace OpticaPro.Models
{
    public class ClinicalExam
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Indexed]
        public string PatientId { get; set; }
        public string Date { get; set; }

        // --- 1. ANAMNESIS ---
        public string MotivoConsulta { get; set; }
        public string HistoriaEnfermedad { get; set; }
        public string MedicacionActual { get; set; }

        // Lensometría
        public string LensoSphOD { get; set; }
        public string LensoCylOD { get; set; }
        public string LensoAxisOD { get; set; }
        public string LensoAddOD { get; set; }
        public string LensoSphOI { get; set; }
        public string LensoCylOI { get; set; }
        public string LensoAxisOI { get; set; }
        public string LensoAddOI { get; set; }
        public string LensoTipoLente { get; set; }

        // Antecedentes 
        public string AntecedentesSistemicos { get; set; }
        public string AntecedentesOculares { get; set; }

        // --- 2. REFRACCIÓN ---
        public string SphereOD { get; set; }
        public string CylOD { get; set; }
        public string AxisOD { get; set; }
        public string AddOD { get; set; }
        public string SphereOI { get; set; }
        public string CylOI { get; set; }
        public string AxisOI { get; set; }
        public string AddOI { get; set; }

        public string AvOD { get; set; }
        public string AvOI { get; set; }
        public string AvscOD { get; set; }
        public string AvscOI { get; set; }
        public string Dip { get; set; }

        // Queratometría
        public string K1OD { get; set; }
        public string K2OD { get; set; }
        public string KAxisOD { get; set; }
        public string K1OI { get; set; }
        public string K2OI { get; set; }
        public string KAxisOI { get; set; }

        // --- 3. SALUD OCULAR ---
        public string ParpadosOD { get; set; }
        public string ParpadosOI { get; set; }
        public string PterigionOD { get; set; }
        public string PterigionOI { get; set; }
        public string CorneaOD { get; set; }
        public string CorneaOI { get; set; }
        public string CatarataOD { get; set; }
        public string CatarataOI { get; set; }
        public string GlaucomaOD { get; set; }
        public string GlaucomaOI { get; set; }

        // Fondo de Ojo 
        public string FondoExcavacion { get; set; }
        public string FondoMacula { get; set; }
        public string FondoRetina { get; set; }

        // Motilidad Ocular
        public string MotilidadVersiones { get; set; }
        public string CoverTestLejos { get; set; }
        public string CoverTestCerca { get; set; }
        public string PPC { get; set; }
        public string MotilidadObs { get; set; }

        // --- EXAMEN OBJETIVO (NUEVO) ---
        public string Retinoscopy { get; set; }
        public string Ophthalmoscopy { get; set; }

        // --- PRUEBAS SENSORIALES Y ESPECIALES (NUEVAS) ---
        public string WorthTest { get; set; }
        public string Hirschberg { get; set; }
        public string Ishihara { get; set; }
        public string TitmusFly { get; set; }
        public string Amsler { get; set; }
        public string Arp { get; set; }
        public string Arn { get; set; }

        // --- 4. DIAGNÓSTICO Y PLAN ---
        public string DiagnosticoResumen { get; set; }
        public string PatologiaBinocular { get; set; }
        public string Observaciones { get; set; }

        // Sugerencias 
        public string SugerenciaDiseno { get; set; }
        public string SugerenciaMaterial { get; set; }

        // --- 5. ANEXOS / IMÁGENES ---
        public string AnexosPaths { get; set; }
        // --- 5. IMÁGENES SEPARADAS ---
        public string ImagenFondoOjo { get; set; }
        public string ImagenAnexos { get; set; }
        public string ImagenVersiones { get; set; }
    }
}