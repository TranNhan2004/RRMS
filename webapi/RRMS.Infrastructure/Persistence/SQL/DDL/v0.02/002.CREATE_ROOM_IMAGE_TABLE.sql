CREATE TABLE room_images (
    id              UUID            NOT NULL PRIMARY KEY,
    description     VARCHAR(255)    NULL,
    room_id         UUID            NOT NULL,
    sort_order      INTEGER         NOT NULL DEFAULT 0,
    deleted_at      TIMESTAMPTZ     NULL,
    deleted_by_id   UUID            NULL,
    created_at      TIMESTAMPTZ     NOT NULL,
    created_by_id   UUID            NULL,
    updated_at      TIMESTAMPTZ     NULL,
    updated_by_id   UUID            NULL
);

ALTER TABLE room_images
    ADD CONSTRAINT fk_room_images_room_id
    FOREIGN KEY (room_id) REFERENCES rooms (id);

ALTER TABLE room_images
    ADD CONSTRAINT fk_room_images_created_by_id
    FOREIGN KEY (created_by_id) REFERENCES users (id);

ALTER TABLE room_images
    ADD CONSTRAINT fk_room_images_updated_by_id
    FOREIGN KEY (updated_by_id) REFERENCES users (id);

ALTER TABLE room_images
    ADD CONSTRAINT fk_room_images_deleted_by_id
    FOREIGN KEY (deleted_by_id) REFERENCES users (id);

CREATE INDEX idx_room_images_room_id_sort_order
    ON room_images (room_id, sort_order);
