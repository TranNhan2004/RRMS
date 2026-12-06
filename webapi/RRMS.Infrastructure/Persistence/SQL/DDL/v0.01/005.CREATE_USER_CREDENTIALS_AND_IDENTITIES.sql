CREATE TABLE user_credentials (
    id             UUID          NOT NULL PRIMARY KEY,
    password_hash  VARCHAR(255)  NOT NULL,
    user_id        UUID          NOT NULL,
    deleted_at     TIMESTAMPTZ   NULL,
    deleted_by_id  UUID          NULL,
    created_at     TIMESTAMPTZ   NOT NULL,
    created_by_id  UUID          NULL,
    updated_at     TIMESTAMPTZ   NULL,
    updated_by_id  UUID          NULL
);

ALTER TABLE user_credentials
    ADD CONSTRAINT uq_user_credentials_user_id
    UNIQUE (user_id);

ALTER TABLE user_credentials
    ADD CONSTRAINT fk_user_credentials_user_id
    FOREIGN KEY (user_id) REFERENCES users (id);

ALTER TABLE user_credentials
    ADD CONSTRAINT fk_user_credentials_created_by_id
    FOREIGN KEY (created_by_id) REFERENCES users (id);

ALTER TABLE user_credentials
    ADD CONSTRAINT fk_user_credentials_updated_by_id
    FOREIGN KEY (updated_by_id) REFERENCES users (id);

ALTER TABLE user_credentials
    ADD CONSTRAINT fk_user_credentials_deleted_by_id
    FOREIGN KEY (deleted_by_id) REFERENCES users (id);

CREATE TABLE user_identities (
    id                UUID          NOT NULL PRIMARY KEY,
    provider          VARCHAR(50)   NOT NULL,
    provider_subject  VARCHAR(255)  COLLATE "C" NOT NULL,
    user_id           UUID          NOT NULL,
    deleted_at        TIMESTAMPTZ   NULL,
    deleted_by_id     UUID          NULL,
    created_at        TIMESTAMPTZ   NOT NULL,
    created_by_id     UUID          NULL,
    updated_at        TIMESTAMPTZ   NULL,
    updated_by_id     UUID          NULL
);

ALTER TABLE user_identities
    ADD CONSTRAINT uq_user_identities_user_id
    UNIQUE (user_id);

ALTER TABLE user_identities
    ADD CONSTRAINT uq_user_identities_provider_provider_subject
    UNIQUE (provider, provider_subject);

ALTER TABLE user_identities
    ADD CONSTRAINT fk_user_identities_user_id
    FOREIGN KEY (user_id) REFERENCES users (id);

ALTER TABLE user_identities
    ADD CONSTRAINT fk_user_identities_created_by_id
    FOREIGN KEY (created_by_id) REFERENCES users (id);

ALTER TABLE user_identities
    ADD CONSTRAINT fk_user_identities_updated_by_id
    FOREIGN KEY (updated_by_id) REFERENCES users (id);

ALTER TABLE user_identities
    ADD CONSTRAINT fk_user_identities_deleted_by_id
    FOREIGN KEY (deleted_by_id) REFERENCES users (id);

ALTER TABLE users
    DROP COLUMN password_hash;
