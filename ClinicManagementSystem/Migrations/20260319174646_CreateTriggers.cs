using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicManagementSystem.Migrations
{
    /// <inheritdoc />
    public partial class CreateTriggers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ────────────────────────────────────────────────────
            // TRIGGER 1
            // trg_patients_set_admission_utc
            // BEFORE INSERT on "Patients"
            // Если AdmissionDate не задана (epoch/-infinity), подставляет NOW() UTC.
            // ────────────────────────────────────────────────────
            migrationBuilder.Sql(@"
CREATE OR REPLACE FUNCTION fn_patients_set_admission_utc()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF NEW.""AdmissionDate"" = '-infinity'::timestamptz
       OR NEW.""AdmissionDate"" = 'epoch'::timestamptz
       OR NEW.""AdmissionDate"" IS NULL THEN
        NEW.""AdmissionDate"" := NOW() AT TIME ZONE 'UTC';
    END IF;
    RETURN NEW;
END;
$$;

CREATE TRIGGER trg_patients_set_admission_utc
BEFORE INSERT ON ""Patients""
FOR EACH ROW EXECUTE FUNCTION fn_patients_set_admission_utc();
");

            // ────────────────────────────────────────────────────
            // TRIGGER 2
            // trg_patients_validate_dates
            // BEFORE INSERT OR UPDATE on "Patients"
            // Проверяет: DischargeDate >= AdmissionDate.
            // ────────────────────────────────────────────────────
            migrationBuilder.Sql(@"
CREATE OR REPLACE FUNCTION fn_patients_validate_dates()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF NEW.""DischargeDate"" IS NOT NULL
       AND NEW.""DischargeDate"" < NEW.""AdmissionDate"" THEN
        RAISE EXCEPTION 'DischargeDate (%) cannot be earlier than AdmissionDate (%)',
            NEW.""DischargeDate"", NEW.""AdmissionDate"";
    END IF;
    RETURN NEW;
END;
$$;

CREATE TRIGGER trg_patients_validate_dates
BEFORE INSERT OR UPDATE ON ""Patients""
FOR EACH ROW EXECUTE FUNCTION fn_patients_validate_dates();
");

            // ────────────────────────────────────────────────────
            // TRIGGER 3
            // trg_patients_audit_insert
            // AFTER INSERT on "Patients"
            // Пишет в Audit_Log: поступление нового пациента.
            // ────────────────────────────────────────────────────
            migrationBuilder.Sql(@"
CREATE OR REPLACE FUNCTION fn_patients_audit_insert()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    INSERT INTO ""Audit_Log"" (""Action"", ""EntityName"", ""EntityId"", ""AtUtc"", ""Details"")
    VALUES (
        'Create',
        'Patient',
        NEW.""Id""::text,
        NOW() AT TIME ZONE 'UTC',
        'Пациент поступил: ' || NEW.""LastName"" || ' ' || NEW.""FirstName""
            || COALESCE(', диагноз: ' || NEW.""Disease"", '')
    );
    RETURN NEW;
END;
$$;

CREATE TRIGGER trg_patients_audit_insert
AFTER INSERT ON ""Patients""
FOR EACH ROW EXECUTE FUNCTION fn_patients_audit_insert();
");

            // ────────────────────────────────────────────────────
            // TRIGGER 4
            // trg_patients_audit_discharge
            // AFTER UPDATE on "Patients"
            // Срабатывает, когда DischargeDate меняется с NULL на значение (выписка).
            // ────────────────────────────────────────────────────
            migrationBuilder.Sql(@"
CREATE OR REPLACE FUNCTION fn_patients_audit_discharge()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF OLD.""DischargeDate"" IS NULL AND NEW.""DischargeDate"" IS NOT NULL THEN
        INSERT INTO ""Audit_Log"" (""Action"", ""EntityName"", ""EntityId"", ""AtUtc"", ""Details"")
        VALUES (
            'Discharge',
            'Patient',
            NEW.""Id""::text,
            NOW() AT TIME ZONE 'UTC',
            'Пациент выписан: ' || NEW.""LastName"" || ' ' || NEW.""FirstName""
                || ', дата выписки: ' || TO_CHAR(NEW.""DischargeDate"", 'YYYY-MM-DD HH24:MI')
        );
    END IF;
    RETURN NEW;
END;
$$;

CREATE TRIGGER trg_patients_audit_discharge
AFTER UPDATE ON ""Patients""
FOR EACH ROW EXECUTE FUNCTION fn_patients_audit_discharge();
");

            // ────────────────────────────────────────────────────
            // TRIGGER 5
            // trg_doctors_audit_insert
            // AFTER INSERT on "Doctors"
            // Пишет в Audit_Log: регистрация нового врача.
            // ────────────────────────────────────────────────────
            migrationBuilder.Sql(@"
CREATE OR REPLACE FUNCTION fn_doctors_audit_insert()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    INSERT INTO ""Audit_Log"" (""Action"", ""EntityName"", ""EntityId"", ""AtUtc"", ""Details"")
    VALUES (
        'Create',
        'Doctor',
        NEW.""Id""::text,
        NOW() AT TIME ZONE 'UTC',
        'Новый врач зарегистрирован: ' || NEW.""LastName"" || ' ' || NEW.""FirstName""
            || COALESCE(', специализация: ' || NEW.""Specialty"", '')
    );
    RETURN NEW;
END;
$$;

CREATE TRIGGER trg_doctors_audit_insert
AFTER INSERT ON ""Doctors""
FOR EACH ROW EXECUTE FUNCTION fn_doctors_audit_insert();
");

            // ────────────────────────────────────────────────────
            // TRIGGER 6
            // trg_doctors_cascade_unassign
            // AFTER DELETE on "Doctors"
            // При удалении врача снимает его с пациентов (DoctorId → NULL),
            // чтобы не оставалось «висячих» ссылок.
            // ────────────────────────────────────────────────────
            migrationBuilder.Sql(@"
CREATE OR REPLACE FUNCTION fn_doctors_cascade_unassign()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    UPDATE ""Patients""
    SET ""DoctorId"" = NULL
    WHERE ""DoctorId"" = OLD.""Id"";
    RETURN OLD;
END;
$$;

CREATE TRIGGER trg_doctors_cascade_unassign
AFTER DELETE ON ""Doctors""
FOR EACH ROW EXECUTE FUNCTION fn_doctors_cascade_unassign();
");

            // ────────────────────────────────────────────────────
            // TRIGGER 7
            // trg_treatment_audit_insert
            // AFTER INSERT on "TreatmentEntries"
            // Пишет в Audit_Log каждую новую запись журнала лечения.
            // ────────────────────────────────────────────────────
            migrationBuilder.Sql(@"
CREATE OR REPLACE FUNCTION fn_treatment_audit_insert()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    INSERT INTO ""Audit_Log"" (""Action"", ""EntityName"", ""EntityId"", ""AtUtc"", ""Details"")
    VALUES (
        'Create',
        'TreatmentEntry',
        NEW.""Id""::text,
        NOW() AT TIME ZONE 'UTC',
        'Запись в журнал лечения: пациент #' || NEW.""PatientId""::text
            || ', врач #' || NEW.""DoctorId""::text
            || ' — ' || LEFT(NEW.""Notes"", 120)
    );
    RETURN NEW;
END;
$$;

CREATE TRIGGER trg_treatment_audit_insert
AFTER INSERT ON ""TreatmentEntries""
FOR EACH ROW EXECUTE FUNCTION fn_treatment_audit_insert();
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"DROP TRIGGER IF EXISTS trg_treatment_audit_insert    ON ""TreatmentEntries"";");
            migrationBuilder.Sql(@"DROP TRIGGER IF EXISTS trg_doctors_cascade_unassign  ON ""Doctors"";");
            migrationBuilder.Sql(@"DROP TRIGGER IF EXISTS trg_doctors_audit_insert      ON ""Doctors"";");
            migrationBuilder.Sql(@"DROP TRIGGER IF EXISTS trg_patients_audit_discharge  ON ""Patients"";");
            migrationBuilder.Sql(@"DROP TRIGGER IF EXISTS trg_patients_audit_insert     ON ""Patients"";");
            migrationBuilder.Sql(@"DROP TRIGGER IF EXISTS trg_patients_validate_dates   ON ""Patients"";");
            migrationBuilder.Sql(@"DROP TRIGGER IF EXISTS trg_patients_set_admission_utc ON ""Patients"";");

            migrationBuilder.Sql(@"DROP FUNCTION IF EXISTS fn_treatment_audit_insert();");
            migrationBuilder.Sql(@"DROP FUNCTION IF EXISTS fn_doctors_cascade_unassign();");
            migrationBuilder.Sql(@"DROP FUNCTION IF EXISTS fn_doctors_audit_insert();");
            migrationBuilder.Sql(@"DROP FUNCTION IF EXISTS fn_patients_audit_discharge();");
            migrationBuilder.Sql(@"DROP FUNCTION IF EXISTS fn_patients_audit_insert();");
            migrationBuilder.Sql(@"DROP FUNCTION IF EXISTS fn_patients_validate_dates();");
            migrationBuilder.Sql(@"DROP FUNCTION IF EXISTS fn_patients_set_admission_utc();");
        }
    }
}
