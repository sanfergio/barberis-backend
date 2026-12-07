ALTER TABLE "Agendamentos" ADD COLUMN "LembreteEnviadoEmUtc" TEXT NULL;
ALTER TABLE "Agendamentos" ADD COLUMN "LembreteReservadoAteUtc" TEXT NULL;
CREATE INDEX "IX_Agendamentos_Status_LembreteEnviadoEmUtc_DataHoraInicio"
    ON "Agendamentos" ("Status", "LembreteEnviadoEmUtc", "DataHoraInicio");
