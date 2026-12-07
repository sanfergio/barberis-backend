ALTER TABLE "Clientes"
    ADD COLUMN "TermosAceitosEmUtc" timestamp with time zone NULL,
    ADD COLUMN "VersaoTermosAceitos" character varying(20) NULL;
