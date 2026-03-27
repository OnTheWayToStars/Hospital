using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicManagementSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddStoredProceduresAndFunctions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE SCHEMA IF NOT EXISTS clinic_api;
                """);

            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION clinic_api.fn_get_doctor_active_patients_count(
                    p_doctor_id integer
                )
                RETURNS integer
                LANGUAGE plpgsql
                AS $$
                DECLARE
                    v_count integer;
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM "Doctors" d WHERE d."Id" = p_doctor_id) THEN
                        RAISE EXCEPTION 'Doctor with id % not found', p_doctor_id;
                    END IF;

                    SELECT COUNT(*)
                    INTO v_count
                    FROM "Patients" p
                    WHERE p."DoctorId" = p_doctor_id
                      AND p."DischargeDate" IS NULL;

                    RETURN v_count;
                END;
                $$;
                """);

            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION clinic_api.fn_get_patient_treatment_entries_count(
                    p_patient_id integer
                )
                RETURNS integer
                LANGUAGE plpgsql
                AS $$
                DECLARE
                    v_count integer;
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM "Patients" p WHERE p."Id" = p_patient_id) THEN
                        RAISE EXCEPTION 'Patient with id % not found', p_patient_id;
                    END IF;

                    SELECT COUNT(*)
                    INTO v_count
                    FROM "TreatmentEntries" te
                    WHERE te."PatientId" = p_patient_id;

                    RETURN v_count;
                END;
                $$;
                """);

            migrationBuilder.Sql("""
                CREATE OR REPLACE PROCEDURE clinic_api.sp_assign_doctor_to_patient(
                    p_patient_id integer,
                    p_doctor_id integer
                )
                LANGUAGE plpgsql
                AS $$
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM "Patients" p WHERE p."Id" = p_patient_id) THEN
                        RAISE EXCEPTION 'Patient with id % not found', p_patient_id;
                    END IF;

                    IF NOT EXISTS (SELECT 1 FROM "Doctors" d WHERE d."Id" = p_doctor_id) THEN
                        RAISE EXCEPTION 'Doctor with id % not found', p_doctor_id;
                    END IF;

                    UPDATE "Patients"
                    SET "DoctorId" = p_doctor_id
                    WHERE "Id" = p_patient_id;

                    INSERT INTO "Audit_Log" ("Action", "EntityName", "EntityId", "AtUtc", "Details")
                    VALUES (
                        'AssignDoctor',
                        'Patient',
                        p_patient_id::text,
                        CURRENT_TIMESTAMP,
                        'Doctor #' || p_doctor_id::text || ' assigned to patient #' || p_patient_id::text
                    );
                END;
                $$;
                """);

            migrationBuilder.Sql("""
                CREATE OR REPLACE PROCEDURE clinic_api.sp_discharge_patient(
                    p_patient_id integer,
                    p_discharge_date timestamp with time zone DEFAULT CURRENT_TIMESTAMP
                )
                LANGUAGE plpgsql
                AS $$
                DECLARE
                    v_admission_date timestamp with time zone;
                    v_current_discharge timestamp with time zone;
                BEGIN
                    SELECT p."AdmissionDate", p."DischargeDate"
                    INTO v_admission_date, v_current_discharge
                    FROM "Patients" p
                    WHERE p."Id" = p_patient_id;

                    IF v_admission_date IS NULL THEN
                        RAISE EXCEPTION 'Patient with id % not found', p_patient_id;
                    END IF;

                    IF v_current_discharge IS NOT NULL THEN
                        RAISE EXCEPTION 'Patient with id % is already discharged', p_patient_id;
                    END IF;

                    IF p_discharge_date < v_admission_date THEN
                        RAISE EXCEPTION
                            'DischargeDate (%) cannot be earlier than AdmissionDate (%)',
                            p_discharge_date,
                            v_admission_date;
                    END IF;

                    UPDATE "Patients"
                    SET "DischargeDate" = p_discharge_date
                    WHERE "Id" = p_patient_id;

                    INSERT INTO "Audit_Log" ("Action", "EntityName", "EntityId", "AtUtc", "Details")
                    VALUES (
                        'Discharge',
                        'Patient',
                        p_patient_id::text,
                        CURRENT_TIMESTAMP,
                        'Patient #' || p_patient_id::text || ' discharged at '
                        || to_char(p_discharge_date, 'YYYY-MM-DD HH24:MI')
                    );
                END;
                $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP PROCEDURE IF EXISTS clinic_api.sp_discharge_patient(integer, timestamp with time zone);
                """);
            migrationBuilder.Sql("""
                DROP PROCEDURE IF EXISTS clinic_api.sp_assign_doctor_to_patient(integer, integer);
                """);
            migrationBuilder.Sql("""
                DROP FUNCTION IF EXISTS clinic_api.fn_get_patient_treatment_entries_count(integer);
                """);
            migrationBuilder.Sql("""
                DROP FUNCTION IF EXISTS clinic_api.fn_get_doctor_active_patients_count(integer);
                """);
            migrationBuilder.Sql("""
                DROP SCHEMA IF EXISTS clinic_api;
                """);
        }
    }
}
