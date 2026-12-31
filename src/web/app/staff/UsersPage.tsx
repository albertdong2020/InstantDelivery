// 用户列表（管理员）：分页、排序，每行一个“编辑”，双击行也打开修改角色的弹窗。
// 角色在数据库里不能排序，所以没有角色的表头。老界面的“删除”没有作用，不放。
import { useState } from 'react';
import { MessageError } from '../shared/Message';
import { PageBar } from '../shared/PageBar';
import { usePage, type SortDirection } from '../shared/usePage';
import { pl } from '../text/pl';
import { ChangeRoleDialog } from './ChangeRoleDialog';

export interface StaffUser {
  userName: string;
  firstName: string | null;
  lastName: string | null;
  role: string;
}

interface Sort {
  property: string;
  direction: SortDirection;
}

const pageSizes = [10, 20, 30, 40, 50, 100];

function arrow(sort: Sort | undefined, property: string): string {
  if (sort?.property !== property) {
    return '';
  }
  return sort.direction === 'Ascending' ? ' ▲' : ' ▼';
}

export function UsersPage() {
  const [pageSize, setPageSize] = useState(30);
  const [sort, setSort] = useState<Sort | undefined>(undefined);
  const [editing, setEditing] = useState<StaffUser | null>(null);
  const [version, setVersion] = useState(0);
  const page = usePage<StaffUser>('Users/Page', { pageSize, sort, version });

  // 第一次点是升序，再点倒过来
  const sortBy = (property: string) => {
    setSort((previous) => {
      if (previous?.property === property) {
        return { property, direction: previous.direction === 'Ascending' ? 'Descending' : 'Ascending' };
      }
      return { property, direction: 'Ascending' };
    });
  };

  const header = (property: string, label: string) => (
    <th scope="col">
      <button type="button" className="btn btn-link p-0 text-decoration-none text-reset fw-bold" data-testid={`sort-${property}`} onClick={() => sortBy(property)}>
        {label}{arrow(sort, property)}
      </button>
    </th>
  );

  return (
    <section>
      <h4 className="mb-3">{pl.menuUsers}</h4>
      {page.failed && <MessageError text={pl.loadFailed} />}
      <table className="table table-hover align-middle">
        <thead>
          <tr>
            {header('UserName', pl.userName)}
            {header('FirstName', pl.firstName)}
            {header('LastName', pl.lastName)}
            <th scope="col">{pl.role}</th>
            <th scope="col" />
          </tr>
        </thead>
        <tbody>
          {page.rows.map((user) => (
            <tr key={user.userName} data-testid="row" data-id={user.userName} onDoubleClick={() => setEditing(user)}>
              <td data-testid="cell-userName">{user.userName}</td>
              <td data-testid="cell-firstName">{user.firstName ?? ''}</td>
              <td data-testid="cell-lastName">{user.lastName ?? ''}</td>
              <td data-testid="cell-role">{pl.roleNames[user.role]}</td>
              <td className="text-end">
                <button type="button" className="btn btn-sm btn-outline-primary" data-testid="edit" onClick={() => setEditing(user)}>
                  {pl.edit}
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      <PageBar
        pageIndex={page.pageIndex}
        pageCount={page.pageCount}
        onPageChange={page.setPageIndex}
        pageSize={pageSize}
        pageSizes={pageSizes}
        onPageSizeChange={setPageSize}
      />
      {editing !== null && (
        <ChangeRoleDialog
          user={editing}
          onClose={() => setEditing(null)}
          onSaved={() => {
            setEditing(null);
            setVersion(version + 1);
          }}
        />
      )}
    </section>
  );
}
