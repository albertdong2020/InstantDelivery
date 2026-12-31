// 我的资料：资料和修改密码两个表单放在一页里
import { useEffect, useState } from 'react';
import { api } from '../shared/api';
import { MessageError } from '../shared/Message';
import { PasswordForm } from '../shared/PasswordForm';
import { pl } from '../text/pl';
import { ProfileForm, type CustomerProfile } from './ProfileForm';

export function ProfilePage() {
  const [profile, setProfile] = useState<CustomerProfile | null>(null);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    let current = true;
    api<CustomerProfile>('GET', 'Customers/Profile')
      .then((loaded) => {
        if (current) setProfile(loaded);
      })
      .catch(() => {
        if (current) setFailed(true);
      });
    return () => {
      current = false;
    };
  }, []);

  if (failed) {
    return <div className="container py-4"><MessageError text={pl.loadFailed} /></div>;
  }
  if (profile === null) {
    return <p className="container py-4">{pl.loading}</p>;
  }
  return (
    <section className="container-fluid py-2">
      <h3>{pl.profileTitle}</h3>
      <h4>{profile.firstName} {profile.lastName}</h4>
      <p data-testid="rank">{pl.rank}: {profile.rankDescription}</p>
      <div className="row">
        <div className="col-xl-6 mb-4">
          <ProfileForm
            profile={profile}
            onSaved={(names) => setProfile((previous) => previous && { ...previous, ...names })}
          />
        </div>
        <div className="col-xl-6">
          <PasswordForm />
        </div>
      </div>
    </section>
  );
}
