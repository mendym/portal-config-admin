-- Portal Config — initial schema (MySQL 8.0+)
--
-- The schema is intentionally narrow: one table for funding-entity (brand)
-- records. Visual theme, login copy, and login stats all live inside the
-- `theme` JSON column so adding/removing display tokens doesn't require a
-- schema migration. The merchant portal reads whichever keys it knows about
-- and ignores the rest.

CREATE DATABASE IF NOT EXISTS portal_config
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

USE portal_config;

CREATE TABLE IF NOT EXISTS funding_entities (
    id               CHAR(36)     NOT NULL,
    slug             VARCHAR(64)  NOT NULL,
    name             VARCHAR(200) NOT NULL,
    primary_hostname VARCHAR(255) NOT NULL,
    alt_hostnames    JSON         NOT NULL DEFAULT (JSON_ARRAY()),
    theme            JSON         NOT NULL DEFAULT (JSON_OBJECT()),
    support_email    VARCHAR(255) NULL,
    support_phone    VARCHAR(64)  NULL,
    created_at       DATETIME(6)  NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    updated_at       DATETIME(6)  NOT NULL DEFAULT CURRENT_TIMESTAMP(6) ON UPDATE CURRENT_TIMESTAMP(6),

    PRIMARY KEY (id),
    UNIQUE KEY uq_funding_entities_slug (slug),
    UNIQUE KEY uq_funding_entities_primary_hostname (primary_hostname)
) ENGINE=InnoDB;
