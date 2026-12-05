ALTER TABLE notifications
    DROP COLUMN is_read;

CREATE INDEX idx_notifications_user_id_read_at
    ON notifications (user_id, read_at);
