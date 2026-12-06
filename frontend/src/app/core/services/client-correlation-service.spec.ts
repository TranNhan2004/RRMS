import { ClientCorrelationService } from './client-correlation-service';

describe('ClientCorrelationService', () => {
  const uuidV7Pattern = /^[0-9a-f]{8}-[0-9a-f]{4}-7[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/;
  let service: ClientCorrelationService;

  beforeEach(() => {
    sessionStorage.clear();
    service = new ClientCorrelationService();
  });

  afterEach(() => {
    vi.restoreAllMocks();
    sessionStorage.clear();
  });

  it('creates a UUIDv7 action ID with the current timestamp and stores it', () => {
    const timestamp = 1_700_000_000_123;
    vi.spyOn(Date, 'now').mockReturnValue(timestamp);

    const id = service.startAction();

    expect(id).toMatch(uuidV7Pattern);
    expect(parseInt(id.replaceAll('-', '').slice(0, 12), 16)).toBe(timestamp);
    expect(service.getOrStartAction()).toBe(id);
    service.completeAction();
    expect(service.getClientActionId()).toBeNull();
  });

  it('creates independent UUIDv7 request IDs without changing the action', () => {
    const actionId = service.startAction();
    const first = service.createRequestId();
    const second = service.createRequestId();

    expect(first).toMatch(uuidV7Pattern);
    expect(second).toMatch(uuidV7Pattern);
    expect(first).not.toBe(second);
    expect(service.getClientActionId()).toBe(actionId);
  });
});
