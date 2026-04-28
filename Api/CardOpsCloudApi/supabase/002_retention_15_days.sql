create extension if not exists pg_cron;

create or replace function public.cleanup_cardops_old_data(days_to_keep integer default 15)
returns void
language plpgsql
as $$
begin
    delete from public.operations
    where status in (3, 4, 5)
      and created_at_utc < (now() at time zone 'utc') - make_interval(days => days_to_keep);

    delete from public.agents
    where updated_at_utc < (now() at time zone 'utc') - make_interval(days => days_to_keep);
end;
$$;

select cron.unschedule(jobid)
from cron.job
where jobname = 'cardops_cleanup_15_days';

select cron.schedule(
    'cardops_cleanup_15_days',
    '15 3 * * *',
    $$select public.cleanup_cardops_old_data(15);$$
);
