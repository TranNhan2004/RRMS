ALTER TABLE rooms 
    DROP COLUMN rental_region_id,
    ADD COLUMN address_line_id      UUID    NOT NULL,
    ADD COLUMN landlord_id          UUID    NOT NULL;

ALTER TABLE rooms
    ADD CONSTRAINT fk_rooms_landlord_id
    FOREIGN KEY (landlord_id) REFERENCES users (id);

ALTER TABLE rooms
    ADD CONSTRAINT fk_rooms_address_line_id
    FOREIGN KEY (address_line_id) REFERENCES address_lines (id);

CREATE INDEX idx_rooms_landlord_id
    ON rooms (landlord_id);

CREATE INDEX idx_rooms_address_line_id
    ON rooms (address_line_id);

ALTER TABLE room_images
    ADD COLUMN is_default       BOOLEAN NOT NULL DEFAULT FALSE;

DROP TABLE rental_regions;