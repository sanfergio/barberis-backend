BEGIN;

ALTER TABLE "Barbearias"
    ADD COLUMN "EnderecoValidado" boolean NOT NULL DEFAULT false,
    ADD COLUMN "AdsStatus" boolean NOT NULL DEFAULT false;

COMMIT;
