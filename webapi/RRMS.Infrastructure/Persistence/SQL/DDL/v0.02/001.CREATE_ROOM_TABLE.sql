ALTER TABLE address_lines
    ADD COLUMN latitude DOUBLE PRECISION NULL,
    ADD COLUMN longitude DOUBLE PRECISION NULL;

CREATE TABLE rental_regions (
    id                      UUID            NOT NULL PRIMARY KEY,
    name                    VARCHAR(255)    NOT NULL,
    description             VARCHAR(1000)   NULL,
    address_line_id         UUID            NOT NULL,
    landlord_id             UUID            NOT NULL,
    deleted_at              TIMESTAMPTZ     NULL,
    deleted_by_id           UUID            NULL,
    created_at              TIMESTAMPTZ     NOT NULL,
    created_by_id           UUID            NULL,
    updated_at              TIMESTAMPTZ     NULL,
    updated_by_id           UUID            NULL
);

ALTER TABLE rental_regions
    ADD CONSTRAINT fk_rental_regions_landlord_id
    FOREIGN KEY (landlord_id) REFERENCES users (id);

ALTER TABLE rental_regions
    ADD CONSTRAINT fk_rental_regions_address_line_id
    FOREIGN KEY (address_line_id) REFERENCES address_lines (id);

ALTER TABLE rental_regions
    ADD CONSTRAINT fk_rental_regions_created_by_id
    FOREIGN KEY (created_by_id) REFERENCES users (id);

ALTER TABLE rental_regions
    ADD CONSTRAINT fk_rental_regions_updated_by_id
    FOREIGN KEY (updated_by_id) REFERENCES users (id);

ALTER TABLE rental_regions
    ADD CONSTRAINT fk_rental_regions_deleted_by_id
    FOREIGN KEY (deleted_by_id) REFERENCES users (id);

CREATE INDEX idx_rental_regions_name
    ON rental_regions (name);

CREATE INDEX idx_rental_regions_landlord_id
    ON rental_regions (landlord_id);

CREATE INDEX idx_rental_regions_address_line_id
    ON rental_regions (address_line_id);


CREATE TABLE rooms (
    id                      UUID            NOT NULL PRIMARY KEY,
    name                    VARCHAR(255)    NOT NULL,
    description             VARCHAR(1000)   NULL,
    has_wifi                BOOLEAN         NOT NULL DEFAULT TRUE,
    has_air_conditioner     BOOLEAN         NOT NULL DEFAULT FALSE,
    average_rating          REAL            NOT NULL,
    status                  VARCHAR(50)     NOT NULL,
    rental_region_id        UUID            NOT NULL,
    approver_id             UUID            NULL,
    deleted_at              TIMESTAMPTZ     NULL,
    deleted_by_id           UUID            NULL,
    created_at              TIMESTAMPTZ     NOT NULL,
    created_by_id           UUID            NULL,
    updated_at              TIMESTAMPTZ     NULL,
    updated_by_id           UUID            NULL
);

ALTER TABLE rooms
    ADD CONSTRAINT fk_rooms_rental_region_id
    FOREIGN KEY (rental_region_id) REFERENCES rental_regions (id);

ALTER TABLE rooms
    ADD CONSTRAINT fk_rooms_approver_id
    FOREIGN KEY (approver_id) REFERENCES users (id);

ALTER TABLE rooms
    ADD CONSTRAINT fk_rooms_created_by_id
    FOREIGN KEY (created_by_id) REFERENCES users (id);

ALTER TABLE rooms
    ADD CONSTRAINT fk_rooms_updated_by_id
    FOREIGN KEY (updated_by_id) REFERENCES users (id);

ALTER TABLE rooms
    ADD CONSTRAINT fk_rooms_deleted_by_id
    FOREIGN KEY (deleted_by_id) REFERENCES users (id);

CREATE INDEX idx_rooms_name
    ON rooms (name);

CREATE INDEX idx_rooms_rental_region_id
    ON rooms (rental_region_id);

CREATE INDEX idx_rooms_approver_id
    ON rooms (approver_id);


CREATE TABLE room_charges (
    id                      UUID            NOT NULL PRIMARY KEY,
    charge                  NUMERIC(18, 2)  NOT NULL,
    deposit                 NUMERIC(18, 2)  NULL,
    electricity_charge      NUMERIC(18, 2)  NOT NULL,
    water_charge            NUMERIC(18, 2)  NOT NULL,
    water_charge_type       VARCHAR(50)     NOT NULL,
    service_charge          NUMERIC(18, 2)  NULL,
    wifi_charge             NUMERIC(18, 2)  NULL,
    rubbish_charge          NUMERIC(18, 2)  NULL,
    start_date              DATE            NOT NULL,
    end_date                DATE            NULL,
    room_id                 UUID            NOT NULL,
    deleted_at              TIMESTAMPTZ     NULL,
    deleted_by_id           UUID            NULL,
    created_at              TIMESTAMPTZ     NOT NULL,
    created_by_id           UUID            NULL,
    updated_at              TIMESTAMPTZ     NULL,
    updated_by_id           UUID            NULL
);

ALTER TABLE room_charges
    ADD CONSTRAINT fk_room_charges_room_id
    FOREIGN KEY (room_id) REFERENCES rooms (id);

ALTER TABLE room_charges
    ADD CONSTRAINT fk_room_charges_approver_id
    FOREIGN KEY (approver_id) REFERENCES users (id);

ALTER TABLE room_charges
    ADD CONSTRAINT fk_room_charges_created_by_id
    FOREIGN KEY (created_by_id) REFERENCES users (id);

ALTER TABLE room_charges
    ADD CONSTRAINT fk_room_charges_updated_by_id
    FOREIGN KEY (updated_by_id) REFERENCES users (id);

ALTER TABLE room_charges
    ADD CONSTRAINT fk_room_charges_deleted_by_id
    FOREIGN KEY (deleted_by_id) REFERENCES users (id);

CREATE INDEX idx_room_charges_charge
    ON room_charges (charge);

CREATE INDEX idx_room_charges_room_id
    ON room_charges (room_id);


CREATE TABLE room_codes (
    id                      UUID            NOT NULL PRIMARY KEY,
    code                    VARCHAR(50)     NOT NULL,
    description             VARCHAR(1000)   NULL,
    status                  VARCHAR(50)     NOT NULL,
    current_occupants       SMALLINT        NOT NULL DEFAULT 0,
    max_occupants           SMALLINT        NOT NULL DEFAULT 1,
    room_id                 UUID            NOT NULL,
    deleted_at              TIMESTAMPTZ     NULL,
    deleted_by_id           UUID            NULL,
    created_at              TIMESTAMPTZ     NOT NULL,
    created_by_id           UUID            NULL,
    updated_at              TIMESTAMPTZ     NULL,
    updated_by_id           UUID            NULL
);

ALTER TABLE room_codes
    ADD CONSTRAINT fk_room_codes_room_id
    FOREIGN KEY (room_id) REFERENCES rooms (id);

ALTER TABLE room_codes
    ADD CONSTRAINT fk_room_codes_approver_id
    FOREIGN KEY (approver_id) REFERENCES users (id);

ALTER TABLE room_codes
    ADD CONSTRAINT fk_room_codes_created_by_id
    FOREIGN KEY (created_by_id) REFERENCES users (id);

ALTER TABLE room_codes
    ADD CONSTRAINT fk_room_codes_updated_by_id
    FOREIGN KEY (updated_by_id) REFERENCES users (id);

ALTER TABLE room_codes
    ADD CONSTRAINT fk_room_codes_deleted_by_id
    FOREIGN KEY (deleted_by_id) REFERENCES users (id);

CREATE INDEX idx_room_codes_room_id_code
    ON room_codes (room_id, code);

CREATE INDEX idx_room_codes_room_id
    ON room_codes (room_id);


CREATE TABLE rentals (
    id                      UUID            NOT NULL PRIMARY KEY,
    deposit_amount          NUMERIC(18, 2)  NULL,
    rental_type             VARCHAR(50)     NOT NULL,
    start_date              DATE            NOT NULL,
    end_date                DATE            NULL,
    room_code_id            UUID            NOT NULL,
    tenant_id               UUID            NOT NULL,
    deleted_at              TIMESTAMPTZ     NULL,
    deleted_by_id           UUID            NULL,
    created_at              TIMESTAMPTZ     NOT NULL,
    created_by_id           UUID            NULL,
    updated_at              TIMESTAMPTZ     NULL,
    updated_by_id           UUID            NULL
);

ALTER TABLE rentals
    ADD CONSTRAINT fk_rentals_room_code_id
    FOREIGN KEY (room_code_id) REFERENCES room_codes (id);

ALTER TABLE rentals
    ADD CONSTRAINT fk_rentals_tenant_id
    FOREIGN KEY (tenant_id) REFERENCES users (id);

ALTER TABLE rentals
    ADD CONSTRAINT fk_rentals_approver_id
    FOREIGN KEY (approver_id) REFERENCES users (id);

ALTER TABLE rentals
    ADD CONSTRAINT fk_rentals_created_by_id
    FOREIGN KEY (created_by_id) REFERENCES users (id);

ALTER TABLE rentals
    ADD CONSTRAINT fk_rentals_updated_by_id
    FOREIGN KEY (updated_by_id) REFERENCES users (id);

ALTER TABLE rentals
    ADD CONSTRAINT fk_rentals_deleted_by_id
    FOREIGN KEY (deleted_by_id) REFERENCES users (id);

CREATE INDEX idx_rentals_room_code_id
    ON rentals (room_code_id);

CREATE INDEX idx_rentals_tenant_id
    ON rentals (tenant_id);