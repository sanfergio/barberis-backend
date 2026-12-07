ALTER TABLE "Agendamentos"
    ADD COLUMN "LembreteEnviadoEmUtc" timestamp with time zone NULL,
    ADD COLUMN "LembreteReservadoAteUtc" timestamp with time zone NULL;

CREATE INDEX "IX_Agendamentos_Status_LembreteEnviadoEmUtc_DataHoraInicio"
    ON "Agendamentos" ("Status", "LembreteEnviadoEmUtc", "DataHoraInicio");
