create table if not exists public.operations (
    id uuid primary key,
    request_id varchar(120) not null unique,
    type integer not null,
    status integer not null,
    room varchar(80) not null,
    checkin timestamp with time zone null,
    checkout timestamp with time zone null,
    wait_ms integer null,
    hotel_id varchar(80) null,
    agent_id varchar(120) null,
    result_message varchar(1000) null,
    card_snr varchar(80) null,
    created_at_utc timestamp with time zone not null,
    updated_at_utc timestamp with time zone not null
);

create index if not exists ix_operations_status_created_at_utc
    on public.operations (status, created_at_utc);

create table if not exists public.operation_events (
    id bigserial primary key,
    operation_id uuid not null references public.operations(id) on delete cascade,
    event_type varchar(80) not null,
    event_message varchar(1000) not null,
    created_at_utc timestamp with time zone not null
);

create index if not exists ix_operation_events_operation_id_created_at_utc
    on public.operation_events (operation_id, created_at_utc);

create table if not exists public.agents (
    id varchar(120) primary key,
    hotel_id varchar(80) not null,
    machine_name varchar(120) not null,
    last_heartbeat_utc timestamp with time zone not null,
    is_online boolean not null,
    updated_at_utc timestamp with time zone not null
);

create index if not exists ix_agents_hotel_id_last_heartbeat_utc
    on public.agents (hotel_id, last_heartbeat_utc);
