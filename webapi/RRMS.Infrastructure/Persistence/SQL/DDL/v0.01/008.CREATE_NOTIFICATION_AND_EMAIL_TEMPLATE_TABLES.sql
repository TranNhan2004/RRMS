CREATE TABLE notifications (
    id             UUID         NOT NULL PRIMARY KEY,
    title          TEXT         NOT NULL,
    content        TEXT         NOT NULL,
    data           JSONB        NULL,
    is_read        BOOLEAN      NOT NULL DEFAULT FALSE,
    read_at        TIMESTAMPTZ  NULL,
    user_id        UUID         NOT NULL,
    created_at     TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    created_by_id  UUID         NULL,
    updated_at     TIMESTAMPTZ  NULL,
    updated_by_id  UUID         NULL,
    deleted_at     TIMESTAMPTZ  NULL,
    deleted_by_id  UUID         NULL
);

ALTER TABLE notifications
    ADD CONSTRAINT fk_notifications_user_id
    FOREIGN KEY (user_id) REFERENCES users (id);

ALTER TABLE notifications
    ADD CONSTRAINT fk_notifications_created_by_id
    FOREIGN KEY (created_by_id) REFERENCES users (id);

ALTER TABLE notifications
    ADD CONSTRAINT fk_notifications_updated_by_id
    FOREIGN KEY (updated_by_id) REFERENCES users (id);

ALTER TABLE notifications
    ADD CONSTRAINT fk_notifications_deleted_by_id
    FOREIGN KEY (deleted_by_id) REFERENCES users (id);

CREATE INDEX idx_notifications_user_id
    ON notifications (user_id);

CREATE TABLE email_templates (
    id                UUID         NOT NULL PRIMARY KEY,
    template_key      VARCHAR(50)  NOT NULL,
    subject_template  TEXT         NOT NULL,
    body_template     TEXT         NOT NULL,
    created_at        TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP,
    created_by_id     UUID         NULL,
    updated_at        TIMESTAMPTZ  NULL,
    updated_by_id     UUID         NULL,
    deleted_at        TIMESTAMPTZ  NULL,
    deleted_by_id     UUID         NULL
);

ALTER TABLE email_templates
    ADD CONSTRAINT uq_email_templates_template_key
    UNIQUE (template_key);

ALTER TABLE email_templates
    ADD CONSTRAINT fk_email_templates_created_by_id
    FOREIGN KEY (created_by_id) REFERENCES users (id);

ALTER TABLE email_templates
    ADD CONSTRAINT fk_email_templates_updated_by_id
    FOREIGN KEY (updated_by_id) REFERENCES users (id);

ALTER TABLE email_templates
    ADD CONSTRAINT fk_email_templates_deleted_by_id
    FOREIGN KEY (deleted_by_id) REFERENCES users (id);
