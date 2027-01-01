import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Title } from '@angular/platform-browser';
import { ModalComponent, ModalHeaderComponent, ModalBodyComponent, ModalFooterComponent, ModalTitleDirective } from '@coreui/angular';
import { SharedModule } from '../../components/shared.module';
import { Contractor, ContractorDraft, ContractorsService } from '../../services/contractors.service';

@Component({
  selector: 'fh-contractors',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.Eager,
  imports: [CommonModule, FormsModule, SharedModule, ModalComponent, ModalHeaderComponent, ModalBodyComponent, ModalFooterComponent, ModalTitleDirective],
  templateUrl: './contractors.component.html',
  styleUrl: './contractors.component.scss'
})
export class ContractorsComponent implements OnInit {
  contractors: Contractor[] = [];
  loading = true;
  error = '';
  search = '';
  archived = false;
  editing?: Contractor;
  archiving?: Contractor;
  dialogOpen = false;
  saving = false;
  formError = '';
  success = '';
  draft: ContractorDraft = this.emptyDraft();

  constructor(private service: ContractorsService, title: Title) {
    title.setTitle('Contractors | Facility Hub');
  }

  ngOnInit() { void this.load(); }

  get activeCount() { return this.contractors.filter(c => !c.archived).length; }
  get archivedCount() { return this.contractors.length - this.activeCount; }

  get filtered() {
    const query = this.search.trim().toLowerCase();
    return this.contractors.filter(c => c.archived === this.archived &&
      [c.name, c.trade, c.phoneNumber, c.emailAddress].some(value => value?.toLowerCase().includes(query)));
  }

  async load() {
    this.loading = true;
    this.error = '';
    try {
      this.contractors = await this.service.getAll();
    } catch {
      this.error = 'Could not load your contractors.';
    } finally {
      this.loading = false;
    }
  }

  open(contractor?: Contractor) {
    this.editing = contractor;
    this.draft = contractor ? { name: contractor.name, phoneNumber: contractor.phoneNumber,
      trade: contractor.trade, notes: contractor.notes ?? '', emailAddress: contractor.emailAddress ?? '' } : this.emptyDraft();
    this.formError = '';
    this.dialogOpen = true;
  }

  async save() {
    this.saving = true;
    this.formError = '';
    try {
      await this.service.save(this.draft, this.editing?.id);
      this.success = this.editing ? 'Contractor updated.' : 'Contractor added.';
      this.dialogOpen = false;
      this.archived = false;
      this.search = '';
      await this.load();
    } catch (error) {
      this.formError = typeof error === 'string' ? error : 'Could not save this contractor.';
    } finally {
      this.saving = false;
    }
  }

  confirmArchive(contractor: Contractor) {
    this.formError = '';
    this.archiving = contractor;
  }

  async archive() {
    if (!this.archiving) return;
    this.saving = true;
    this.formError = '';
    try {
      await this.service.archive(this.archiving.id);
      this.success = 'Contractor archived.';
      this.archiving = undefined;
      await this.load();
    } catch (error) {
      this.formError = typeof error === 'string' ? error : 'Could not archive this contractor.';
    } finally {
      this.saving = false;
    }
  }

  private emptyDraft(): ContractorDraft {
    return { name: '', phoneNumber: '', emailAddress: '', trade: '', notes: '' };
  }
}
