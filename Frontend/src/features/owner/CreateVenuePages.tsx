import { useState } from 'react';
import { useNavigate } from 'react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { clubsApi, stadiumsApi } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { sportTypeNames } from '@/shared/lib/labels';
import { Button, Card, CardBody, Checkbox, Container, Field, Input, PageHeader, Select, Textarea, useToast } from '@/shared/ui';
import { CoordinatePicker } from '@/features/shared/VenueMap';
import { tr } from '@/shared/i18n/tr';

export function CreateStadiumPage() {
  const navigate = useNavigate();
  const toast = useToast();
  const queryClient = useQueryClient();

  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [city, setCity] = useState(tr('Ташкент'));
  const [address, setAddress] = useState('');
  const [pricePerHour, setPricePerHour] = useState('150000');
  const [capacity, setCapacity] = useState('14');
  const [sportTypeId, setSportTypeId] = useState('');
  const [facilities, setFacilities] = useState('');
  const [discountPercentage, setDiscountPercentage] = useState('0');
  const [freeCancellationHours, setFreeCancellationHours] = useState('24');
  const [refundPercentage, setRefundPercentage] = useState('100');
  const [latitude, setLatitude] = useState(41.2995);
  const [longitude, setLongitude] = useState(69.2401);

  const { data: sportTypes = [] } = useQuery({
    queryKey: queryKeys.sportTypes,
    queryFn: stadiumsApi.sportTypes,
  });

  const create = useMutation({
    mutationFn: () =>
      stadiumsApi.create({
        name: name.trim(),
        description: description.trim(),
        city: city.trim(),
        address: address.trim(),
        pricePerHour: Number(pricePerHour),
        capacity: Number(capacity),
        sportTypeId: sportTypeId || null,
        facilities: facilities.trim() || null,
        discountPercentage: Number(discountPercentage),
        freeCancellationHours: Number(freeCancellationHours),
        refundPercentage: Number(refundPercentage),
        latitude,
        longitude,
      }),
    onSuccess: (created) => {
      toast.success(tr('Стадион создан и отправлен на модерацию'));
      queryClient.invalidateQueries({ queryKey: queryKeys.myStadiums });
      navigate(`/owner/venues/${created.id}`, { replace: true });
    },
  });

  return (
    <Container className="max-w-3xl pb-12">
      <PageHeader variant="compact" title={tr('Новый стадион')} subtitle={tr('Заполните данные площадки и укажите расположение на карте')} />
      <Card>
        <CardBody>
          <form
            onSubmit={(e) => {
              e.preventDefault();
              create.mutate();
            }}
            className="space-y-4"
          >
            <Field label={tr('Название')} required>
              <Input required value={name} onChange={(e) => setName(e.target.value)} placeholder={tr('Арена Чиланзар')} />
            </Field>
            <div className="grid gap-4 sm:grid-cols-2">
              <Field label={tr('Вид спорта')}>
                <Select value={sportTypeId} onChange={(e) => setSportTypeId(e.target.value)}>
                  <option value="">{tr('Выберите вид спорта')}</option>
                  {sportTypes
                    .filter((s) => s.isPhysical)
                    .map((s) => (
                      <option key={s.id} value={s.id}>
                        {sportTypeNames[s.name.toLowerCase()] ?? s.name}
                      </option>
                    ))}
                </Select>
              </Field>
              <Field label={tr('Город')} required>
                <Input required value={city} onChange={(e) => setCity(e.target.value)} />
              </Field>
            </div>
            <Field label={tr('Адрес')} required>
              <Input required value={address} onChange={(e) => setAddress(e.target.value)} placeholder={tr('ул. Бунедкор, 12')} />
            </Field>
            <Field label={tr('Описание')} required>
              <Textarea required value={description} onChange={(e) => setDescription(e.target.value)} placeholder={tr('Покрытие, освещение, размер поля...')} />
            </Field>
            <div className="grid gap-4 sm:grid-cols-3">
              <Field label={tr('Цена за час (сум)')} required>
                <Input type="number" min={0} required value={pricePerHour} onChange={(e) => setPricePerHour(e.target.value)} />
              </Field>
              <Field label={tr('Вместимость (чел.)')} required>
                <Input type="number" min={1} required value={capacity} onChange={(e) => setCapacity(e.target.value)} />
              </Field>
              <Field label={tr('Скидка (%)')}>
                <Input type="number" min={0} max={90} value={discountPercentage} onChange={(e) => setDiscountPercentage(e.target.value)} />
              </Field>
            </div>
            <div className="grid gap-4 sm:grid-cols-2">
              <Field label={tr('Бесплатная отмена за (часов)')}>
                <Input type="number" min={0} value={freeCancellationHours} onChange={(e) => setFreeCancellationHours(e.target.value)} />
              </Field>
              <Field label={tr('Процент возврата (%)')}>
                <Input type="number" min={0} max={100} value={refundPercentage} onChange={(e) => setRefundPercentage(e.target.value)} />
              </Field>
            </div>
            <Field label={tr('Инфраструктура')}>
              <Input value={facilities} onChange={(e) => setFacilities(e.target.value)} placeholder={tr('Искусственный газон, крытый зал, LED-освещение')} />
            </Field>
            <CoordinatePicker
              latitude={latitude}
              longitude={longitude}
              onChange={(lat, lng) => {
                setLatitude(lat);
                setLongitude(lng);
              }}
            />
            <div className="flex justify-end gap-2 pt-2">
              <Button variant="outline" onClick={() => navigate('/owner')}>
                {tr('Отмена')}
              </Button>
              <Button type="submit" loading={create.isPending}>
                {tr('Создать стадион')}
              </Button>
            </div>
          </form>
        </CardBody>
      </Card>
    </Container>
  );
}

export function CreateClubPage() {
  const navigate = useNavigate();
  const toast = useToast();
  const queryClient = useQueryClient();

  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [city, setCity] = useState(tr('Ташкент'));
  const [address, setAddress] = useState('');
  const [pricePerHour, setPricePerHour] = useState('25000');
  const [fullVenuePricePerHour, setFullVenuePricePerHour] = useState('');
  const [totalPCs, setTotalPCs] = useState('20');
  const [vipZoneAvailable, setVipZoneAvailable] = useState(true);
  const [consoleZoneAvailable, setConsoleZoneAvailable] = useState(false);
  const [freeCancellationHours, setFreeCancellationHours] = useState('12');
  const [refundPercentage, setRefundPercentage] = useState('100');
  const [latitude, setLatitude] = useState(41.2995);
  const [longitude, setLongitude] = useState(69.2401);

  const create = useMutation({
    mutationFn: () =>
      clubsApi.create({
        name: name.trim(),
        description: description.trim(),
        city: city.trim(),
        address: address.trim(),
        pricePerHour: Number(pricePerHour),
        fullVenuePricePerHour: fullVenuePricePerHour ? Number(fullVenuePricePerHour) : null,
        totalPCs: Number(totalPCs),
        vipZoneAvailable,
        consoleZoneAvailable,
        freeCancellationHours: Number(freeCancellationHours),
        refundPercentage: Number(refundPercentage),
        latitude,
        longitude,
      }),
    onSuccess: (created) => {
      toast.success(tr('Компьютерный клуб создан!'));
      queryClient.invalidateQueries({ queryKey: queryKeys.myStadiums });
      navigate(`/owner/venues/${created.id}`, { replace: true });
    },
  });

  return (
    <Container className="max-w-3xl pb-12">
      <PageHeader variant="compact" title={tr('Новый компьютерный клуб')} subtitle={tr('Создайте клуб и затем добавьте рабочие места и игры')} />
      <Card>
        <CardBody>
          <form
            onSubmit={(e) => {
              e.preventDefault();
              create.mutate();
            }}
            className="space-y-4"
          >
            <Field label={tr('Название клуба')} required>
              <Input required value={name} onChange={(e) => setName(e.target.value)} placeholder="CyberArena Pro" />
            </Field>
            <div className="grid gap-4 sm:grid-cols-2">
              <Field label={tr('Город')} required>
                <Input required value={city} onChange={(e) => setCity(e.target.value)} />
              </Field>
              <Field label={tr('Адрес')} required>
                <Input required value={address} onChange={(e) => setAddress(e.target.value)} />
              </Field>
            </div>
            <Field label={tr('Описание')} required>
              <Textarea required value={description} onChange={(e) => setDescription(e.target.value)} placeholder={tr('Железо, зоны, атмосфера...')} />
            </Field>
            <div className="grid gap-4 sm:grid-cols-3">
              <Field label={tr('Цена ПК / час (сум)')} required>
                <Input type="number" min={0} required value={pricePerHour} onChange={(e) => setPricePerHour(e.target.value)} />
              </Field>
              <Field label={tr('Аренда всего зала / час')}>
                <Input type="number" min={0} value={fullVenuePricePerHour} onChange={(e) => setFullVenuePricePerHour(e.target.value)} />
              </Field>
              <Field label={tr('Количество ПК')} required>
                <Input type="number" min={1} required value={totalPCs} onChange={(e) => setTotalPCs(e.target.value)} />
              </Field>
            </div>
            <div className="flex flex-wrap gap-6">
              <Checkbox label={tr('Есть VIP-зона')} checked={vipZoneAvailable} onChange={(e) => setVipZoneAvailable(e.target.checked)} />
              <Checkbox label={tr('Есть консольная зона (PS/Xbox)')} checked={consoleZoneAvailable} onChange={(e) => setConsoleZoneAvailable(e.target.checked)} />
            </div>
            <div className="grid gap-4 sm:grid-cols-2">
              <Field label={tr('Бесплатная отмена за (часов)')}>
                <Input type="number" min={0} value={freeCancellationHours} onChange={(e) => setFreeCancellationHours(e.target.value)} />
              </Field>
              <Field label={tr('Процент возврата (%)')}>
                <Input type="number" min={0} max={100} value={refundPercentage} onChange={(e) => setRefundPercentage(e.target.value)} />
              </Field>
            </div>
            <CoordinatePicker
              isClub
              latitude={latitude}
              longitude={longitude}
              onChange={(lat, lng) => {
                setLatitude(lat);
                setLongitude(lng);
              }}
            />
            <div className="flex justify-end gap-2 pt-2">
              <Button variant="outline" onClick={() => navigate('/owner')}>
                {tr('Отмена')}
              </Button>
              <Button type="submit" loading={create.isPending}>
                {tr('Создать клуб')}
              </Button>
            </div>
          </form>
        </CardBody>
      </Card>
    </Container>
  );
}
