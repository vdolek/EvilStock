import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApplicationRef } from '@angular/core';
import { TagsService, listAccountsResource } from '../api/generated';
import { TestBed } from '@angular/core/testing';
import { cacheInterceptor } from './cache.interceptor';

function setup() {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(withInterceptors([cacheInterceptor])), provideHttpClientTesting()],
  });
  return { tags: TestBed.inject(TagsService), controller: TestBed.inject(HttpTestingController) };
}

function read(tags: TagsService): unknown[] {
  const bodies: unknown[] = [];
  tags.listTags().subscribe((body) => {
    bodies.push(body);
  });
  return bodies;
}

describe('cacheInterceptor', () => {
  it('shows the last response of a read at once and then the fresh one', async () => {
    const { controller } = setup();
    const accounts = TestBed.runInInjectionContext(() => listAccountsResource());
    const stable = () => TestBed.inject(ApplicationRef).whenStable();

    TestBed.tick();
    controller.expectOne('/api/accounts').flush([{ name: 'Invest' }]);
    await stable();
    accounts.reload();
    TestBed.tick();
    await stable();

    expect(accounts.isLoading()).toBe(false);
    expect(accounts.value()).toEqual([{ name: 'Invest' }]);

    controller.expectOne('/api/accounts').flush([{ name: 'Spoření' }]);
    await stable();

    expect(accounts.value()).toEqual([{ name: 'Spoření' }]);
  });

  it('leaves out a fresh response the same as the last one', () => {
    const { tags, controller } = setup();

    read(tags);
    controller.expectOne('/api/tags').flush([{ name: 'Penze' }]);
    const bodies = read(tags);

    expect(bodies).toEqual([[{ name: 'Penze' }]]);
    controller.expectOne('/api/tags').flush([{ name: 'Penze' }]);
    expect(bodies).toEqual([[{ name: 'Penze' }]]);
  });

  it('forgets every response on a write', () => {
    const { tags, controller } = setup();

    read(tags);
    controller.expectOne('/api/tags').flush([{ name: 'Penze' }]);
    tags.createTag({ name: 'Děti' }).subscribe();
    controller.expectOne({ method: 'POST', url: '/api/tags' }).flush({});
    const bodies = read(tags);

    expect(bodies).toEqual([]);
    controller.expectOne('/api/tags').flush([{ name: 'Děti' }, { name: 'Penze' }]);
    expect(bodies).toEqual([[{ name: 'Děti' }, { name: 'Penze' }]]);
  });
});
